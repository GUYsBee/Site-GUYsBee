using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services.Shop;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public static class Invoicing
{
    /// <summary>Informations obligatoires avant d'émettre un document qui ne pourra plus être corrigé.</summary>
    public static bool IsReady(InvoiceSettings s) =>
        !string.IsNullOrWhiteSpace(s.SellerName) && !string.IsNullOrWhiteSpace(s.AddressLine) && !string.IsNullOrWhiteSpace(s.Siret)
        && (s.VatExempt || !string.IsNullOrWhiteSpace(s.VatNumber));

    /// <summary>Factures ni avoirs, ni annulées par un avoir.</summary>
    private static IQueryable<Invoice> Active(AppDbContext db) =>
        db.Invoices.AsNoTracking().Where(i => i.CreditedInvoiceId == null && !db.Invoices.Any(c => c.CreditedInvoiceId == i.Id));

    public static async Task<Dictionary<int, Invoice>> ActiveByEntryAsync(AppDbContext db) =>
        (await Active(db).Where(i => i.AccountingEntryId != null).ToListAsync())
            .GroupBy(i => i.AccountingEntryId!.Value).ToDictionary(g => g.Key, g => g.First());

    public static async Task<Dictionary<int, Invoice>> ActiveByOrderAsync(AppDbContext db) =>
        (await Active(db).Where(i => i.OrderId != null).ToListAsync())
            .GroupBy(i => i.OrderId!.Value).ToDictionary(g => g.Key, g => g.First());

    /// <summary>Numérote, fige les coordonnées du vendeur et enregistre.</summary>
    public static async Task IssueAsync(AppDbContext db, Invoice invoice, InvoiceSettings seller)
    {
        invoice.SellerName = seller.SellerName.Trim();
        invoice.SellerAddress = $"{seller.AddressLine}\n{seller.PostalCode} {seller.City}".Trim();
        invoice.SellerContact = string.Join(" · ", new[] { seller.Phone, seller.Email }.Where(v => !string.IsNullOrWhiteSpace(v)));
        invoice.SellerSiret = seller.Siret.Trim();
        invoice.SellerVatNumber = seller.VatExempt ? null : seller.VatNumber.Trim();
        invoice.VatExempt = seller.VatExempt;
        invoice.VatRate = seller.VatExempt ? 0 : seller.VatRate;
        invoice.FooterNote = seller.FooterNote;
        await NumberAsync(db, invoice, seller.NumberPrefix);
    }

    /// <summary>Avoir : reprend la facture à l'identique avec des quantités négatives.</summary>
    public static async Task<Invoice> CreditAsync(AppDbContext db, Invoice original, string prefix)
    {
        var credit = new Invoice
        {
            SaleDate = original.SaleDate,
            CustomerName = original.CustomerName, CustomerAddress = original.CustomerAddress, CustomerEmail = original.CustomerEmail,
            OrderId = original.OrderId, AccountingEntryId = original.AccountingEntryId,
            CreditedInvoiceId = original.Id, CreditedNumber = original.Number,
            SellerName = original.SellerName, SellerAddress = original.SellerAddress, SellerContact = original.SellerContact,
            SellerSiret = original.SellerSiret, SellerVatNumber = original.SellerVatNumber,
            VatExempt = original.VatExempt, VatRate = original.VatRate, FooterNote = original.FooterNote,
            Lines = original.Lines.Select(l => new InvoiceLine { Label = l.Label, Quantity = -l.Quantity, UnitPrice = l.UnitPrice }).ToList()
        };
        await NumberAsync(db, credit, prefix);
        return credit;
    }

    // Numérotation continue par année, commune aux factures et aux avoirs.
    private static async Task NumberAsync(AppDbContext db, Invoice invoice, string prefix)
    {
        invoice.IssuedOn = Accounting.Today;
        invoice.Year = invoice.IssuedOn.Year;
        prefix = string.IsNullOrWhiteSpace(prefix) ? "FA" : prefix.Trim();
        var last = await db.Invoices.Where(i => i.Year == invoice.Year && i.Sequence > 0).MaxAsync(i => (int?)i.Sequence) ?? 0;

        // Une ancienne facture importée peut déjà porter un numéro de la même série.
        var series = $"{prefix}-{invoice.Year}-";
        var imported = await db.Invoices.Where(i => i.IsImported && i.Number.StartsWith(series)).Select(i => i.Number).ToListAsync();
        foreach (var number in imported)
            if (int.TryParse(number.AsSpan(series.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var used))
                last = Math.Max(last, used);

        invoice.Sequence = last + 1;
        invoice.Number = $"{series}{invoice.Sequence:0000}";
        invoice.Total = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
    }

    /// <summary>Vente ajoutée aux recettes par la facture elle-même (et non saisie avant elle).</summary>
    public static bool AddedSale(Invoice invoice, AccountingEntry entry) =>
        entry.Id == invoice.AccountingEntryId && entry.Label == SaleLabel(invoice.Number);

    public static string SaleLabel(string number) => "Facture " + number;

    /// <summary>Supprime la facture, son avoir, leurs documents et la vente que la facture avait créée.</summary>
    public static async Task<bool> DeleteAsync(AppDbContext db, ReceiptStore files, int id)
    {
        var invoices = await db.Invoices.Include(i => i.Lines).Where(i => i.Id == id || i.CreditedInvoiceId == id).ToListAsync();
        if (!invoices.Any(i => i.Id == id)) return false;

        var ids = invoices.Select(i => i.Id).ToList();
        var entryIds = invoices.Where(i => i.AccountingEntryId != null).Select(i => i.AccountingEntryId!.Value).Distinct().ToList();
        var stillUsed = await db.Invoices.Where(i => !ids.Contains(i.Id) && i.AccountingEntryId != null)
            .Select(i => i.AccountingEntryId!.Value).ToListAsync();
        var sales = (await db.AccountingEntries.Where(e => entryIds.Contains(e.Id)).ToListAsync())
            .Where(e => !stillUsed.Contains(e.Id) && invoices.Any(i => AddedSale(i, e)))
            .ToList();

        db.Invoices.RemoveRange(invoices);
        db.AccountingEntries.RemoveRange(sales);
        await db.SaveChangesAsync();
        foreach (var name in invoices.Select(i => i.FileName).Concat(sales.Select(e => e.ReceiptFile)))
            files.Delete(name);
        return true;
    }

    /// <summary>Enregistre d'anciennes factures, avec au besoin la recette correspondante.</summary>
    public static async Task ImportAsync(AppDbContext db, IReadOnlyList<ImportedInvoice> rows, SaleDefaults? sale)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var sequences = new Dictionary<int, int>();
        foreach (var row in rows)
        {
            var year = row.Date.Year;
            if (!sequences.TryGetValue(year, out var sequence))
                sequence = await db.Invoices.Where(i => i.Year == year && i.Sequence < 0).MinAsync(i => (int?)i.Sequence) ?? 0;
            // Numéros d'ordre négatifs : ces factures ne décalent pas la numérotation du site.
            sequences[year] = --sequence;

            var invoice = new Invoice
            {
                IsImported = true, Year = year, Sequence = sequence, Number = row.Number,
                IssuedOn = row.Date, SaleDate = row.Date, CustomerName = row.Customer, CustomerAddress = row.Address,
                Total = row.Amount, FileName = row.FileName
            };
            if (sale is not null)
            {
                var entry = new AccountingEntry
                {
                    Kind = AccountingKind.Sale, Date = row.Date, Label = SaleLabel(row.Number), Category = sale.Category,
                    Party = row.Customer, PaymentMode = sale.PaymentMode, Amount = row.Amount
                };
                db.AccountingEntries.Add(entry);
                await db.SaveChangesAsync();
                invoice.AccountingEntryId = entry.Id;
            }
            db.Invoices.Add(invoice);
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }

    public static async Task<HashSet<string>> UsedNumbersAsync(AppDbContext db) =>
        (await db.Invoices.Select(i => i.Number).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
}

public record ImportedInvoice(string Number, DateOnly Date, string Customer, decimal Amount, string Address = "", string? FileName = null);

public record SaleDefaults(string Category, PaymentMode PaymentMode);
