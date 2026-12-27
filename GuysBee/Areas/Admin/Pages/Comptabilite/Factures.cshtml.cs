using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class FacturesModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IntegrationSettings _settings;
    private readonly ReceiptStore _files;
    public FacturesModel(AppDbContext db, IntegrationSettings settings, ReceiptStore files) { _db = db; _settings = settings; _files = files; }

    public bool Ready { get; private set; }
    public List<Invoice> Invoices { get; private set; } = new();
    public HashSet<int> Credited { get; private set; } = new();
    public List<Order> OrdersWithoutInvoice { get; private set; } = new();
    private List<AccountingEntry> _entries = new();

    public async Task OnGetAsync()
    {
        Ready = Invoicing.IsReady(await _settings.GetInvoiceAsync());
        Invoices = await _db.Invoices.AsNoTracking()
            .OrderByDescending(i => i.IssuedOn).ThenByDescending(i => i.Sequence).ToListAsync();
        Credited = Invoices.Where(i => i.CreditedInvoiceId != null).Select(i => i.CreditedInvoiceId!.Value).ToHashSet();
        _entries = await _db.AccountingEntries.AsNoTracking().Where(e => e.Kind == AccountingKind.Sale).ToListAsync();

        var invoiced = (await Invoicing.ActiveByOrderAsync(_db)).Keys.ToList();
        OrdersWithoutInvoice = await _db.Orders.AsNoTracking()
            .Where(o => Accounting.PaidStatuses.Contains(o.Status) && !invoiced.Contains(o.Id))
            .OrderByDescending(o => o.CreatedUtc).Take(50).ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (await Invoicing.DeleteAsync(_db, _files, id))
            TempData["Message"] = SiteText.Pick("Facture supprimée.", "Invoice deleted.");
        return RedirectToPage();
    }

    /// <summary>Message de confirmation : dit précisément ce qui sera effacé.</summary>
    public string DeleteWarning(Invoice invoice)
    {
        var text = SiteText.Pick($"Supprimer définitivement la facture {invoice.Number} ?", $"Permanently delete invoice {invoice.Number}?");
        var credit = Invoices.FirstOrDefault(i => i.CreditedInvoiceId == invoice.Id);
        if (credit is not null)
            text += SiteText.Pick($" Son avoir {credit.Number} sera supprimé aussi.", $" Its credit note {credit.Number} will be deleted too.");
        if (_entries.Any(e => Invoicing.AddedSale(invoice, e)))
            text += SiteText.Pick(" La vente qu’elle avait ajoutée aux recettes sera retirée.", " The sale it added to your income will be removed.");
        if (!invoice.IsImported)
            text += SiteText.Pick(" Si vous l’avez déjà envoyée à un client, préférez un avoir.", " If you have already sent it to a customer, use a credit note instead.");
        return text;
    }
}
