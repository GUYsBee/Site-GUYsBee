using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public record MonthTotal(int Month, decimal Sales, decimal Expenses);

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ReceiptStore _receipts;
    public IndexModel(AppDbContext db, ReceiptStore receipts) { _db = db; _receipts = receipts; }

    [BindProperty(SupportsGet = true, Name = "annee")] public int? Year { get; set; }
    /// <summary>0 = toute l'année.</summary>
    [BindProperty(SupportsGet = true, Name = "mois")] public int Month { get; set; }

    public int SelectedYear { get; private set; }
    public List<int> Years { get; private set; } = new();
    public List<LedgerRow> Rows { get; private set; } = new();
    public List<MonthTotal> Months { get; private set; } = new();
    /// <summary>Saisies qui disposent d'une facture en cours de validité.</summary>
    public Dictionary<int, Invoice> EntryInvoices { get; private set; } = new();
    public int PendingExpenses { get; private set; }

    public decimal OnlineSales => Rows.Where(r => r.OrderId is not null).Sum(r => r.Amount);
    public decimal OtherSales => Rows.Where(r => r.OrderId is null && r.Kind == AccountingKind.Sale).Sum(r => r.Amount);
    public decimal Sales => OnlineSales + OtherSales;
    public decimal Expenses => Rows.Where(r => r.Kind == AccountingKind.Expense).Sum(r => r.Amount);

    public async Task OnGetAsync()
    {
        var yearRows = await LoadYearAsync();
        Months = Enumerable.Range(1, 12)
            .Select(m => new MonthTotal(m,
                yearRows.Where(r => r.Date.Month == m && r.Kind == AccountingKind.Sale).Sum(r => r.Amount),
                yearRows.Where(r => r.Date.Month == m && r.Kind == AccountingKind.Expense).Sum(r => r.Amount)))
            .ToList();
        Rows = Period(yearRows);
        EntryInvoices = await Invoicing.ActiveByEntryAsync(_db);
        PendingExpenses = (await _db.AccountingEntries.Where(e => e.Kind == AccountingKind.Expense).Select(e => e.Amount).ToListAsync())
            .Count(a => a == 0);
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var rows = Period(await LoadYearAsync());
        var period = Month is >= 1 and <= 12 ? $"{SelectedYear}-{Month:00}" : SelectedYear.ToString(CultureInfo.InvariantCulture);
        return File(Accounting.ToCsv(rows), "text/csv", $"comptabilite-guysbee-{period}.csv");
    }

    public async Task<IActionResult> OnGetReceiptAsync(int id)
    {
        var name = await _db.AccountingEntries.Where(e => e.Id == id).Select(e => e.ReceiptFile).FirstOrDefaultAsync();
        if (_receipts.Find(name) is not { } file) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(file.Path, file.ContentType);
    }

    private async Task<List<LedgerRow>> LoadYearAsync()
    {
        var all = await Accounting.LoadLedgerAsync(_db);
        Years = all.Select(r => r.Date.Year).Append(Accounting.Today.Year).Distinct().OrderDescending().ToList();
        SelectedYear = Year ?? Accounting.Today.Year;
        return all.Where(r => r.Date.Year == SelectedYear).ToList();
    }

    private List<LedgerRow> Period(List<LedgerRow> rows) =>
        Month is >= 1 and <= 12 ? rows.Where(r => r.Date.Month == Month).ToList() : rows;

    public static string MonthName(int month)
    {
        var name = CultureInfo.CurrentUICulture.DateTimeFormat.GetMonthName(month);
        return char.ToUpper(name[0], CultureInfo.CurrentUICulture) + name[1..];
    }
}
