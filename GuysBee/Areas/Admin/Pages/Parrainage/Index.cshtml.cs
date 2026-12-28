using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Parrainage;

[RequestSizeLimit(GalleryService.MaxRequestBytes)]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;
    private readonly ShopSettings _shop;
    private readonly IntegrationSettings _integrations;
    private readonly GalleryService _gallery;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner, ShopSettings shop, IntegrationSettings integrations, GalleryService gallery)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
        _shop = shop;
        _integrations = integrations;
        _gallery = gallery;
    }

    public List<SponsorshipPlan> Plans { get; private set; } = new();
    public bool ShopEnabled { get; private set; }
    public bool PayPalReady { get; private set; }
    public bool PayPalLive { get; private set; }
    public ExperienceBanner Banner { get; private set; } = new();
    public Dictionary<int, List<MediaAsset>> Extras { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveBannerAsync(ExperienceBanner banner)
    {
        if (string.IsNullOrWhiteSpace(banner.Title))
        {
            TempData["Error"] = SiteText.Pick("Le grand titre du bandeau est obligatoire.", "The banner title is required.");
            return RedirectToPage();
        }
        if (!string.IsNullOrWhiteSpace(banner.ButtonLabel)
            && (string.IsNullOrWhiteSpace(banner.ButtonUrl) || !TextTools.IsSafeUrl(banner.ButtonUrl)))
        {
            TempData["Error"] = SiteText.Pick("Indiquez un lien de bouton valide vers une page du site ou une adresse https://.", "Enter a valid website button link or an https:// address.");
            return RedirectToPage();
        }

        banner.Lead = _cleaner.Clean(banner.Lead);
        banner.LeadEn = string.IsNullOrWhiteSpace(banner.LeadEn) ? "" : _cleaner.Clean(banner.LeadEn);
        banner.ButtonUrl = string.IsNullOrWhiteSpace(banner.ButtonUrl) ? "" : TextTools.LocalPath(banner.ButtonUrl);
        await ExperienceBanners.SaveAsync(_db, ExperienceBanners.Parrainage, banner);
        TempData["Message"] = SiteText.Pick("Bandeau du parrainage enregistré.", "Sponsorship banner saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string name, string? nameEn, string? subtitle, string? subtitleEn,
        string? description, string? descriptionEn, string yearlyPrice,
        string benefits, string? benefitsEn, bool isFeatured, bool isOnlineEnabled, bool isVisible, IFormFile? photo, bool removePhoto,
        [Bind(Prefix = "gallery")] GalleryInput gallery)
    {
        var plan = await _db.SponsorshipPlans.FindAsync(id);
        if (plan is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || !AdminInput.TryPrice(yearlyPrice, out var parsedYearlyPrice) || parsedYearlyPrice < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom et un prix valable pour 12 mois sont obligatoires.", "Enter a name and a valid price for 12 months.");
            return RedirectToPage();
        }
        var previousMain = plan.MediaId;

        plan.Name = name.Trim();
        plan.NameEn = NullIfWhite(nameEn);
        plan.Subtitle = subtitle?.Trim() ?? "";
        plan.SubtitleEn = NullIfWhite(subtitleEn);
        plan.Description = _cleaner.Clean(description);
        plan.DescriptionEn = NullIfWhite(descriptionEn) is { } en ? _cleaner.Clean(en) : null;
        plan.YearlyPrice = parsedYearlyPrice;
        plan.Benefits = benefits.Trim();
        plan.BenefitsEn = NullIfWhite(benefitsEn);
        plan.IsFeatured = isFeatured;
        plan.IsOnlineEnabled = isOnlineEnabled;
        plan.IsVisible = isVisible;

        if (removePhoto) plan.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                plan.MediaId = baseName is null ? plan.MediaId : await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB.");
                return RedirectToPage();
            }
        }

        await _db.SaveChangesAsync();
        var photos = await _gallery.SaveAsync(GalleryOwner.SponsorshipPlan, plan.Id, gallery, previousMain, plan.MediaId);
        plan.MediaId = photos.MainMediaId;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"La formule « {plan.Name} » est enregistrée.", $"Plan ‘{SiteText.Pick(plan.Name, plan.NameEn)}’ saved.");
        if (photos.Errors.Count > 0) TempData["Error"] = string.Join(" ", photos.Errors);
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Banner = await ExperienceBanners.LoadAsync(_db, ExperienceBanners.Parrainage);
        Plans = await _db.SponsorshipPlans.AsNoTracking().Include(p => p.Media)
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        Extras = await _gallery.LoadAsync(GalleryOwner.SponsorshipPlan);
        Photos = await AdminPhoto.LibraryAsync(_db);
        ShopEnabled = (await _shop.GetAsync()).Enabled;
        var paypal = await _integrations.GetPayPalAsync();
        PayPalReady = paypal.Enabled && paypal.IsConfigured;
        PayPalLive = paypal.IsLive;
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
