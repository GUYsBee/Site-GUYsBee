using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class PendingExpenseInput
{
    public int Id { get; set; }
    public string? Date { get; set; }
    public string? Label { get; set; }
    public string? Party { get; set; }
    public string? Category { get; set; }
    public PaymentMode PaymentMode { get; set; }
    public string? Amount { get; set; }
    public bool Remove { get; set; }
}

[RequestSizeLimit(MaxRequestBytes)]
public class ImporterDepensesModel : PageModel
{
    public const int MaxFiles = 20;
    private const long MaxRequestBytes = 60 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly ReceiptStore _files;
    public ImporterDepensesModel(AppDbContext db, ReceiptStore files) { _db = db; _files = files; }

    [BindProperty] public List<PendingExpenseInput> Rows { get; set; } = new();

    public List<string> Errors { get; } = new();

    public async Task OnGetAsync()
    {
        Rows = (await PendingAsync()).Select(e => new PendingExpenseInput
        {
            Id = e.Id,
            Date = e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Label = e.Label,
            Party = e.Party,
            Category = e.Category,
            PaymentMode = e.PaymentMode
        }).ToList();
    }

    public async Task<IActionResult> OnPostUploadAsync(List<IFormFile> documents)
    {
        if (documents.Count is 0 or > MaxFiles)
        {
            TempData["Error"] = SiteText.Pick($"Choisissez entre 1 et {MaxFiles} fichiers à la fois.", $"Choose between 1 and {MaxFiles} files at a time.");
            return RedirectToPage();
        }

        var rejected = new List<string>();
        var added = 0;
        foreach (var document in documents)
        {
            var saved = await _files.SaveAsync(document);
            if (saved is null)
            {
                rejected.Add(Path.GetFileName(document.FileName));
                continue;
            }
            var label = Path.GetFileNameWithoutExtension(document.FileName).Trim();
            // Montant à zéro : la dépense reste « à compléter » et ne fausse pas les totaux.
            _db.AccountingEntries.Add(new AccountingEntry
            {
                Kind = AccountingKind.Expense, Date = Accounting.Today, ReceiptFile = saved,
                Label = label.Length == 0 ? "Facture fournisseur" : label[..Math.Min(label.Length, 200)],
                Category = "Autre dépense", PaymentMode = PaymentMode.Other
            });
            added++;
        }
        await _db.SaveChangesAsync();

        if (added > 0)
            TempData["Message"] = SiteText.Pick($"{added} fichier(s) importé(s). Complétez maintenant les montants.", $"{added} file(s) imported. Now fill in the amounts.");
        if (rejected.Count > 0)
            TempData["Error"] = SiteText.Pick("Fichiers refusés (photo ou PDF de 10 Mo maximum) : ", "Rejected files (photo or PDF, 10 MB at most): ") + string.Join(", ", rejected);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var pending = (await PendingAsync()).ToDictionary(e => e.Id);
        var removed = new List<AccountingEntry>();
        var completed = 0;

        foreach (var row in Rows)
        {
            if (!pending.TryGetValue(row.Id, out var entry)) continue;
            if (row.Remove)
            {
                _db.AccountingEntries.Remove(entry);
                removed.Add(entry);
                continue;
            }

            var name = string.IsNullOrWhiteSpace(row.Label) ? entry.Label : row.Label.Trim();
            decimal amount = 0;
            if (!string.IsNullOrWhiteSpace(row.Amount) && !InvoiceCsv.TryAmount(row.Amount, out amount))
                Errors.Add(SiteText.Pick($"{name} : montant non reconnu.", $"{name}: unrecognised amount."));
            if (!DateOnly.TryParseExact(row.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                Errors.Add(SiteText.Pick($"{name} : date manquante.", $"{name}: missing date."));
            else
                entry.Date = date;
            entry.Label = name;
            entry.Party = string.IsNullOrWhiteSpace(row.Party) ? null : row.Party.Trim();
            if (Accounting.ExpenseCategories.Any(c => c.Fr == row.Category)) entry.Category = row.Category!;
            entry.PaymentMode = row.PaymentMode;
            entry.Amount = amount;
            if (amount > 0) completed++;
        }
        if (Errors.Count > 0) return Page();

        await _db.SaveChangesAsync();
        foreach (var entry in removed) _files.Delete(entry.ReceiptFile);
        TempData["Message"] = SiteText.Pick($"Enregistré : {completed} dépense(s) complétée(s), {removed.Count} retirée(s).", $"Saved: {completed} expense(s) completed, {removed.Count} removed.");
        return RedirectToPage();
    }

    private async Task<List<AccountingEntry>> PendingAsync() =>
        (await _db.AccountingEntries.Where(e => e.Kind == AccountingKind.Expense).ToListAsync())
            .Where(e => e.Amount == 0).OrderBy(e => e.Id).ToList();
}
