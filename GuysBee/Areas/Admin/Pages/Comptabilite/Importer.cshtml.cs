using System.Globalization;
using System.Text;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class ImportInput
{
    public string? Number { get; set; }
    public string? Date { get; set; }
    public string? Customer { get; set; }
    public string? Amount { get; set; }
    public bool AddToSales { get; set; }
    public string Category { get; set; } = "Autre vente";
    public PaymentMode PaymentMode { get; set; } = PaymentMode.Other;
}

[RequestSizeLimit(ReceiptStore.MaxBytes + 1024 * 1024)]
public class ImporterModel : PageModel
{
    private const long MaxCsvBytes = 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly ReceiptStore _files;
    public ImporterModel(AppDbContext db, ReceiptStore files) { _db = db; _files = files; }

    [BindProperty] public ImportInput Input { get; set; } = new();

    public List<string> Errors { get; private set; } = new();

    public void OnGet() { }

    public IActionResult OnGetTemplate() =>
        File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(InvoiceCsv.Template)).ToArray(), "text/csv", "modele-factures.csv");

    public async Task<IActionResult> OnPostDocumentAsync(IFormFile? document)
    {
        var number = Input.Number?.Trim() ?? "";
        if (number.Length == 0)
            Errors.Add(SiteText.Pick("Indiquez le numéro de la facture.", "Enter the invoice number."));
        else if ((await Invoicing.UsedNumbersAsync(_db)).Contains(number))
            Errors.Add(SiteText.Pick($"La facture {number} existe déjà.", $"Invoice {number} already exists."));
        if (!DateOnly.TryParseExact(Input.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            Errors.Add(SiteText.Pick("Indiquez la date de la facture.", "Enter the invoice date."));
        if (string.IsNullOrWhiteSpace(Input.Customer))
            Errors.Add(SiteText.Pick("Indiquez le nom du client.", "Enter the customer’s name."));
        if (!InvoiceCsv.TryAmount(Input.Amount, out var amount))
            Errors.Add(SiteText.Pick("Indiquez un montant supérieur à zéro, par exemple 125,50.", "Enter an amount above zero, for example 125.50."));
        CheckCategory();
        if (document is not { Length: > 0 })
            Errors.Add(SiteText.Pick("Choisissez le fichier de la facture.", "Choose the invoice file."));
        if (Errors.Count > 0) return Page();

        var fileName = await _files.SaveAsync(document!);
        if (fileName is null)
        {
            Errors.Add(SiteText.Pick("Fichier refusé : envoyez une photo (JPG, PNG, WebP) ou un PDF de 10 Mo maximum.", "File rejected: send a photo (JPG, PNG, WebP) or a PDF of 10 MB at most."));
            return Page();
        }
        await Invoicing.ImportAsync(_db, [new ImportedInvoice(number, date, Input.Customer!.Trim(), amount, FileName: fileName)], Sale());

        TempData["Message"] = SiteText.Pick($"Facture {number} importée. Vous pouvez en ajouter une autre.", $"Invoice {number} imported. You can add another one.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCsvAsync(IFormFile? csv)
    {
        CheckCategory();
        if (csv is not { Length: > 0 and <= MaxCsvBytes } || !Path.GetExtension(csv.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            Errors.Add(SiteText.Pick("Choisissez un fichier CSV de 1 Mo maximum (dans Excel : Fichier › Enregistrer sous › CSV).", "Choose a CSV file of 1 MB at most (in Excel: File › Save as › CSV)."));
        if (Errors.Count > 0) return Page();

        using var buffer = new MemoryStream();
        await csv!.CopyToAsync(buffer);
        var (rows, errors) = InvoiceCsv.Read(buffer.ToArray());
        if (errors.Count > 0)
        {
            Errors = errors.Take(20).Prepend(SiteText.Pick("Rien n’a été importé. Corrigez le fichier puis recommencez.", "Nothing was imported. Fix the file and try again.")).ToList();
            return Page();
        }

        var used = await Invoicing.UsedNumbersAsync(_db);
        var added = rows.Where(r => !used.Contains(r.Number)).ToList();
        await Invoicing.ImportAsync(_db, added, Sale());

        var skipped = rows.Count - added.Count;
        TempData["Message"] = SiteText.Pick($"{added.Count} facture(s) importée(s).", $"{added.Count} invoice(s) imported.")
            + (skipped > 0 ? SiteText.Pick($" {skipped} déjà présente(s), ignorée(s).", $" {skipped} already present, skipped.") : "");
        return RedirectToPage("Factures");
    }

    private void CheckCategory()
    {
        if (Input.AddToSales && !Accounting.SaleCategories.Any(c => c.Fr == Input.Category))
            Errors.Add(SiteText.Pick("Choisissez la catégorie de la vente.", "Choose the sale category."));
    }

    private SaleDefaults? Sale() => Input.AddToSales ? new SaleDefaults(Input.Category, Input.PaymentMode) : null;
}
