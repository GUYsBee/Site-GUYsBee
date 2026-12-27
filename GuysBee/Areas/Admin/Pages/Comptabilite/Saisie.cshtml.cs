using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class EntryInput
{
    public string? Date { get; set; }
    public string? Label { get; set; }
    public string? Category { get; set; }
    public string? Party { get; set; }
    public PaymentMode PaymentMode { get; set; }
    public string? Amount { get; set; }
    public bool RemoveReceipt { get; set; }
}

[RequestSizeLimit(ReceiptStore.MaxBytes + 1024 * 1024)]
public class SaisieModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ReceiptStore _receipts;
    public SaisieModel(AppDbContext db, ReceiptStore receipts) { _db = db; _receipts = receipts; }

    [BindProperty] public EntryInput Input { get; set; } = new();

    public int Id { get; private set; }
    public AccountingKind Kind { get; private set; }
    public bool HasReceipt { get; private set; }
    /// <summary>Numéro de la facture émise : le montant ne peut alors plus changer.</summary>
    public string? InvoiceNumber { get; private set; }
    public List<string> Errors { get; } = new();

    public async Task<IActionResult> OnGetAsync(int id, string? type)
    {
        Id = id;
        if (id == 0)
        {
            Kind = type == "depense" ? AccountingKind.Expense : AccountingKind.Sale;
            Input.Date = Accounting.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return Page();
        }

        var entry = await _db.AccountingEntries.FindAsync(id);
        if (entry is null) return NotFound();
        await DescribeAsync(entry);
        Input = new EntryInput
        {
            Date = entry.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Label = entry.Label,
            Category = entry.Category,
            Party = entry.Party,
            PaymentMode = entry.PaymentMode,
            Amount = entry.Amount == 0 ? "" : entry.Amount.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR"))
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, string? type, IFormFile? receipt)
    {
        Id = id;
        AccountingEntry? entry = null;
        if (id != 0)
        {
            entry = await _db.AccountingEntries.FindAsync(id);
            if (entry is null) return NotFound();
            await DescribeAsync(entry);
        }
        else Kind = type == "depense" ? AccountingKind.Expense : AccountingKind.Sale;

        if (!DateOnly.TryParseExact(Input.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            Errors.Add(SiteText.Pick("Indiquez la date.", "Enter the date."));
        if (string.IsNullOrWhiteSpace(Input.Label))
            Errors.Add(SiteText.Pick("Indiquez un libellé.", "Enter a description."));
        if (!Accounting.CategoriesFor(Kind).Any(c => c.Fr == Input.Category))
            Errors.Add(SiteText.Pick("Choisissez une catégorie.", "Choose a category."));
        var amountText = string.Concat((Input.Amount ?? "").Where(c => !char.IsWhiteSpace(c)));
        if (!AdminInput.TryPrice(amountText, out var amount) || (amount = Math.Round(amount, 2)) <= 0)
            Errors.Add(SiteText.Pick("Indiquez un montant supérieur à zéro, par exemple 12,50.", "Enter an amount above zero, for example 12.50."));
        else if (entry is not null && InvoiceNumber is not null && amount != entry.Amount)
            Errors.Add(SiteText.Pick($"Le montant est déjà facturé ({InvoiceNumber}). Faites d’abord un avoir.", $"This amount is already invoiced ({InvoiceNumber}). Issue a credit note first."));
        if (Errors.Count > 0) return Page();

        string? newReceipt = null;
        if (receipt is { Length: > 0 })
        {
            newReceipt = await _receipts.SaveAsync(receipt);
            if (newReceipt is null)
            {
                Errors.Add(SiteText.Pick("Justificatif refusé : envoyez une photo (JPG, PNG, WebP) ou un PDF de 10 Mo maximum.", "Receipt rejected: send a photo (JPG, PNG, WebP) or a PDF of 10 MB at most."));
                return Page();
            }
        }

        if (entry is null)
        {
            entry = new AccountingEntry { Kind = Kind };
            _db.AccountingEntries.Add(entry);
        }
        entry.Date = date;
        entry.Label = Input.Label!.Trim();
        entry.Category = Input.Category!;
        entry.Party = string.IsNullOrWhiteSpace(Input.Party) ? null : Input.Party.Trim();
        entry.PaymentMode = Input.PaymentMode;
        entry.Amount = amount;

        var oldReceipt = entry.ReceiptFile;
        if (newReceipt is not null) entry.ReceiptFile = newReceipt;
        else if (Input.RemoveReceipt) entry.ReceiptFile = null;
        await _db.SaveChangesAsync();
        if (oldReceipt != entry.ReceiptFile) _receipts.Delete(oldReceipt);

        TempData["Message"] = Kind == AccountingKind.Sale
            ? SiteText.Pick("Vente enregistrée.", "Sale saved.")
            : SiteText.Pick("Dépense enregistrée.", "Expense saved.");
        return RedirectToPage("Index", new { annee = date.Year, mois = date.Month });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var entry = await _db.AccountingEntries.FindAsync(id);
        if (entry is null) return NotFound();
        await DescribeAsync(entry);
        if (InvoiceNumber is not null)
        {
            TempData["Error"] = SiteText.Pick($"Cette vente a une facture ({InvoiceNumber}). Faites d’abord un avoir.", $"This sale has an invoice ({InvoiceNumber}). Issue a credit note first.");
            return RedirectToPage("Saisie", new { id });
        }
        _db.AccountingEntries.Remove(entry);
        await _db.SaveChangesAsync();
        _receipts.Delete(entry.ReceiptFile);
        TempData["Message"] = SiteText.Pick("Ligne supprimée.", "Entry deleted.");
        return RedirectToPage("Index", new { annee = entry.Date.Year, mois = entry.Date.Month });
    }

    private async Task DescribeAsync(AccountingEntry entry)
    {
        Kind = entry.Kind;
        HasReceipt = entry.ReceiptFile is not null;
        InvoiceNumber = (await Invoicing.ActiveByEntryAsync(_db)).GetValueOrDefault(entry.Id)?.Number;
    }
}
