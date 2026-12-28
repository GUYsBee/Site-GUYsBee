using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Promotions;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public PromotionPageTexts Texts { get; private set; } = null!;
    public List<ProductVariant> Offers { get; private set; } = new();
    public List<ProductVariant> Available { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Texts = await PromotionPageTexts.LoadAsync(_db);
        // Tri en mémoire : SQLite compare mal les montants quand la culture utilise la virgule décimale.
        var all = (await _db.ProductVariants.AsNoTracking().Include(v => v.Product).ToListAsync())
            .OrderBy(v => v.Product!.SortOrder).ThenBy(v => v.Product!.Name).ThenBy(v => v.Price).ToList();
        Offers = all.Where(v => v.PromoPrice != null).ToList();
        Available = all.Where(v => v.PromoPrice == null && v.IsActive).ToList();
    }

    public static (string Text, string Css) Status(ProductVariant v)
    {
        var today = DateTime.Today;
        if (!v.IsActive || v.Product?.IsActive != true)
            return (SiteText.Pick("Produit masqué", "Product hidden"), "text-bg-secondary");
        if (v.IsOnPromo(DateTime.Now))
            return (SiteText.Pick("En cours", "Live"), "text-bg-success");
        if (v.PromoPrice >= v.Price)
            return (SiteText.Pick("Sans effet : prix réduit trop élevé", "No effect: offer price too high"), "text-bg-danger");
        if (v.PromoEndsOn is { } end && end.Date < today)
            return (SiteText.Pick("Terminée", "Ended"), "text-bg-secondary");
        if (v.Stock <= (v.PromoStopAtStock ?? 0))
            return (SiteText.Pick("Arrêtée : stock bas", "Stopped: low stock"), "text-bg-warning");
        return (SiteText.Pick("Programmée", "Scheduled"), "text-bg-info");
    }

    public async Task<IActionResult> OnPostSaveAsync(int variantId, string? promoPrice, DateTime? startsOn, DateTime? endsOn,
        string? stopAtStock, string? label, string? labelEn)
    {
        var v = await _db.ProductVariants.Include(x => x.Product).FirstOrDefaultAsync(x => x.Id == variantId);
        if (v is null) return NotFound();

        if (!AdminInput.TryPrice(promoPrice, out var price) || price <= 0 || price >= v.Price)
            return Fail(SiteText.Pick($"Le prix réduit doit être un montant inférieur au prix habituel ({v.Price:0.00} €).",
                $"The offer price must be lower than the usual price ({v.Price:0.00} €)."));
        if (startsOn is { } start && endsOn is { } end && end < start)
            return Fail(SiteText.Pick("La date de fin doit suivre la date de début.", "The end date must be after the start date."));
        int? stop = null;
        if (!string.IsNullOrWhiteSpace(stopAtStock))
        {
            if (!AdminInput.TryCount(stopAtStock, out var count))
                return Fail(SiteText.Pick("Le stock d'arrêt doit être un nombre entier.", "The stop-at stock must be a whole number."));
            stop = count;
        }

        v.PromoPrice = price;
        v.PromoStartsOn = startsOn?.Date;
        v.PromoEndsOn = endsOn?.Date;
        v.PromoStopAtStock = stop;
        v.PromoLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        v.PromoLabelEn = string.IsNullOrWhiteSpace(labelEn) ? null : labelEn.Trim();
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Offre enregistrée pour « {v.Product!.Name} - {v.Label} ».", $"Offer saved for {v.Product!.Name} - {v.Label}.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int variantId)
    {
        var v = await _db.ProductVariants.FindAsync(variantId);
        if (v is null) return NotFound();
        v.PromoPrice = null;
        v.PromoStartsOn = null;
        v.PromoEndsOn = null;
        v.PromoStopAtStock = null;
        v.PromoLabel = null;
        v.PromoLabelEn = null;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Offre retirée : le prix habituel s'applique à nouveau.", "Offer removed: the usual price applies again.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveTextsAsync(string? title, string? titleEn, string? intro, string? introEn)
    {
        var values = new Dictionary<string, string>
        {
            [PromotionKeys.Title] = title?.Trim() ?? "",
            [PromotionKeys.TitleEn] = titleEn?.Trim() ?? "",
            [PromotionKeys.Intro] = _cleaner.Clean(intro),
            [PromotionKeys.IntroEn] = _cleaner.Clean(introEn)
        };
        var existing = await _db.SiteSettings.Where(s => s.Key.StartsWith("promo.")).ToListAsync();
        foreach (var (key, value) in values)
        {
            var setting = existing.FirstOrDefault(s => s.Key == key);
            if (setting is null) _db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
            else setting.Value = value;
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Texte de la page enregistré.", "Page wording saved.");
        return RedirectToPage();
    }

    private IActionResult Fail(string message)
    {
        TempData["Error"] = message;
        return RedirectToPage();
    }
}
