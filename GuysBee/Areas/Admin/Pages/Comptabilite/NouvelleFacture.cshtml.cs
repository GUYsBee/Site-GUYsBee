using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class InvoiceLineInput
{
    public string? Label { get; set; }
    public string? Quantity { get; set; }
    public string? UnitPrice { get; set; }
}

public class InvoiceInput
{
    public string? CustomerName { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
    public string? SaleDate { get; set; }
    public string? PaymentTerms { get; set; }
    public List<InvoiceLineInput> Lines { get; set; } = new();
    public bool AddToSales { get; set; }
    public string? Category { get; set; }
    public PaymentMode PaymentMode { get; set; }
}

public class NouvelleFactureModel : PageModel
{
    private const int MinimumRows = 6;
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly AppDbContext _db;
    private readonly IntegrationSettings _settings;
    public NouvelleFactureModel(AppDbContext db, IntegrationSettings settings) { _db = db; _settings = settings; }

    [BindProperty] public InvoiceInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true, Name = "commande")] public int? OrderId { get; set; }
    [BindProperty(SupportsGet = true, Name = "vente")] public int? EntryId { get; set; }

    /// <summary>Les lignes d'une commande en ligne sont reprises telles quelles.</summary>
    public Order? Order { get; private set; }
    public AccountingEntry? Sale { get; private set; }
    public List<string> Errors { get; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (await LoadSourceAsync() is { } result) return result;
        var settings = await _settings.GetInvoiceAsync();
        Input.SaleDate = Format(Accounting.Today);
        Input.PaymentTerms = "À régler à réception.";

        if (Order is not null)
        {
            var billing = !string.IsNullOrWhiteSpace(Order.BillingAddressLine);
            Input.CustomerName = string.IsNullOrWhiteSpace(Order.BillingName) ? Order.CustomerName : Order.BillingName;
            Input.CustomerAddress = billing
                ? $"{Order.BillingAddressLine}\n{Order.BillingPostalCode} {Order.BillingCity}".Trim()
                : $"{Order.AddressLine}\n{Order.PostalCode} {Order.City}".Trim();
            Input.CustomerEmail = Order.CustomerEmail;
            Input.SaleDate = Format(Accounting.LocalDate(Order.PaidUtc ?? Order.CreatedUtc));
            Input.PaymentTerms = settings.PaymentTerms;
        }
        else if (Sale is not null)
        {
            Input.CustomerName = Sale.Party;
            Input.SaleDate = Format(Sale.Date);
            Input.PaymentTerms = $"Réglée. Moyen de paiement : {Accounting.ModeFrench(Sale.PaymentMode)}.";
            Input.Lines.Add(new InvoiceLineInput { Label = Sale.Label, Quantity = "1", UnitPrice = Sale.Amount.ToString("0.00", French) });
        }
        PadLines();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (await LoadSourceAsync() is { } result) return result;
        var settings = await _settings.GetInvoiceAsync();
        if (!Invoicing.IsReady(settings)) return RedirectToPage("Factures");

        if (string.IsNullOrWhiteSpace(Input.CustomerName))
            Errors.Add(SiteText.Pick("Indiquez le nom du client.", "Enter the customer’s name."));
        if (string.IsNullOrWhiteSpace(Input.CustomerAddress))
            Errors.Add(SiteText.Pick("Indiquez l’adresse du client.", "Enter the customer’s address."));
        if (!DateOnly.TryParseExact(Input.SaleDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saleDate))
            Errors.Add(SiteText.Pick("Indiquez la date de la vente.", "Enter the sale date."));

        var lines = Order is not null ? OrderLines(Order) : ReadLines();
        var total = lines.Sum(l => l.Quantity * l.UnitPrice);
        if (total <= 0)
            Errors.Add(SiteText.Pick("Ajoutez au moins une ligne avec un prix.", "Add at least one priced line."));
        else if (Sale is not null && total != Sale.Amount)
            Errors.Add(SiteText.Pick($"Le total de la facture doit être égal à la vente : {Accounting.Money(Sale.Amount)}.", $"The invoice total must match the sale: {Accounting.Money(Sale.Amount)}."));
        var addToSales = Order is null && Sale is null && Input.AddToSales;
        if (addToSales && !Accounting.SaleCategories.Any(c => c.Fr == Input.Category))
            Errors.Add(SiteText.Pick("Choisissez la catégorie de la vente.", "Choose the sale category."));
        if (Errors.Count > 0)
        {
            PadLines();
            return Page();
        }

        var invoice = new Invoice
        {
            SaleDate = saleDate,
            CustomerName = Input.CustomerName!.Trim(),
            CustomerAddress = Input.CustomerAddress!.Trim(),
            CustomerEmail = Input.CustomerEmail?.Trim(),
            PaymentTerms = Input.PaymentTerms?.Trim(),
            OrderId = Order?.Id,
            AccountingEntryId = Sale?.Id,
            Lines = lines
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();
        AccountingEntry? added = null;
        if (addToSales)
        {
            added = new AccountingEntry
            {
                Kind = AccountingKind.Sale, Date = saleDate, Label = "Vente sur facture", Category = Input.Category!,
                Party = invoice.CustomerName, PaymentMode = Input.PaymentMode, Amount = total
            };
            _db.AccountingEntries.Add(added);
            await _db.SaveChangesAsync();
            invoice.AccountingEntryId = added.Id;
        }
        await Invoicing.IssueAsync(_db, invoice, settings);
        if (added is not null)
        {
            added.Label = Invoicing.SaleLabel(invoice.Number);
            await _db.SaveChangesAsync();
        }
        await transaction.CommitAsync();

        TempData["Message"] = SiteText.Pick($"Facture {invoice.Number} créée.", $"Invoice {invoice.Number} created.");
        return RedirectToPage("Facture", new { id = invoice.Id });
    }

    private async Task<IActionResult?> LoadSourceAsync()
    {
        if (OrderId is { } orderId)
        {
            EntryId = null;
            if ((await Invoicing.ActiveByOrderAsync(_db)).TryGetValue(orderId, out var existing))
                return RedirectToPage("Facture", new { id = existing.Id });
            Order = await _db.Orders.AsNoTracking().Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == orderId && Accounting.PaidStatuses.Contains(o.Status));
            if (Order is null) return NotFound();
        }
        else if (EntryId is { } entryId)
        {
            if ((await Invoicing.ActiveByEntryAsync(_db)).TryGetValue(entryId, out var existing))
                return RedirectToPage("Facture", new { id = existing.Id });
            Sale = await _db.AccountingEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == entryId && e.Kind == AccountingKind.Sale);
            if (Sale is null) return NotFound();
        }
        return null;
    }

    public static List<InvoiceLine> OrderLines(Order order)
    {
        var lines = order.Lines.Select(l => new InvoiceLine { Label = l.Label, Quantity = l.Quantity, UnitPrice = l.UnitPrice }).ToList();
        if (order.ShippingCost != 0)
            lines.Add(new InvoiceLine { Label = $"Livraison {order.ShippingMethodLabel}".Trim(), Quantity = 1, UnitPrice = order.ShippingCost });
        var difference = order.Total - lines.Sum(l => l.Quantity * l.UnitPrice);
        if (difference != 0)
            lines.Add(new InvoiceLine { Label = "Ajustement", Quantity = 1, UnitPrice = difference });
        return lines;
    }

    private List<InvoiceLine> ReadLines()
    {
        var lines = new List<InvoiceLine>();
        for (var i = 0; i < Input.Lines.Count; i++)
        {
            var row = Input.Lines[i];
            if (string.IsNullOrWhiteSpace(row.Label) && string.IsNullOrWhiteSpace(row.UnitPrice)) continue;
            var price = string.Concat((row.UnitPrice ?? "").Where(c => !char.IsWhiteSpace(c)));
            var quantityText = string.IsNullOrWhiteSpace(row.Quantity) ? "1" : row.Quantity;
            if (string.IsNullOrWhiteSpace(row.Label) || !AdminInput.TryPrice(price, out var unit)
                || !AdminInput.TryCount(quantityText, out var quantity) || quantity == 0)
            {
                Errors.Add(SiteText.Pick($"Ligne {i + 1} : indiquez une désignation, une quantité et un prix.", $"Line {i + 1}: enter a description, a quantity and a price."));
                continue;
            }
            lines.Add(new InvoiceLine { Label = row.Label.Trim(), Quantity = quantity, UnitPrice = Math.Round(unit, 2) });
        }
        return lines;
    }

    private void PadLines()
    {
        while (Input.Lines.Count < MinimumRows) Input.Lines.Add(new InvoiceLineInput());
    }

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
