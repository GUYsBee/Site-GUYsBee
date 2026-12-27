using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Comptabilite;

public class FactureModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IntegrationSettings _settings;
    private readonly ReceiptStore _files;
    public FactureModel(AppDbContext db, IntegrationSettings settings, ReceiptStore files) { _db = db; _settings = settings; _files = files; }

    public Invoice Invoice { get; private set; } = new();
    public Invoice? Credit { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        if (!Invoice.IsImported) return Page();

        // Une facture importée n'est pas remise en page : on ouvre le document d'origine.
        if (_files.Find(Invoice.FileName) is not { } file) return RedirectToPage("Factures");
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(file.Path, file.ContentType);
    }

    public async Task<IActionResult> OnPostCreditAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        if (Invoice.IsImported || Credit is not null || Invoice.CreditedInvoiceId is not null) return RedirectToPage(new { id });

        var credit = await Invoicing.CreditAsync(_db, Invoice, (await _settings.GetInvoiceAsync()).NumberPrefix);
        TempData["Message"] = SiteText.Pick(
            $"Avoir {credit.Number} créé. Si vous avez remboursé le client, corrigez aussi la vente ou passez la commande à « Remboursée ».",
            $"Credit note {credit.Number} created. If you refunded the customer, also correct the sale or mark the order as ‘Refunded’.");
        return RedirectToPage(new { id = credit.Id });
    }

    private async Task<bool> LoadAsync(int id)
    {
        var invoice = await _db.Invoices.AsNoTracking().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return false;
        Invoice = invoice;
        Credit = await _db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.CreditedInvoiceId == id);
        return true;
    }
}
