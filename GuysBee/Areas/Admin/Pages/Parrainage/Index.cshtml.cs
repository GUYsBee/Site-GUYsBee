using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Parrainage;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;
    private readonly ShopSettings _shop;
    private readonly IntegrationSettings _integrations;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner, ShopSettings shop, IntegrationSettings integrations)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
        _shop = shop;
        _integrations = integrations;
    }

    public List<SponsorshipPlan> Plans { get; private set; } = new();
    public bool ShopEnabled { get; private set; }
    public bool PayPalReady { get; private set; }
    public bool PayPalLive { get; private set; }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync(int id, string name, string? nameEn, string? subtitle, string? subtitleEn,
        string? description, string? descriptionEn, string monthlyPrice, string? yearlyPrice,
        string benefits, string? benefitsEn, bool isFeatured, bool isOnlineEnabled, bool isVisible, IFormFile? photo, bool removePhoto)
    {
        var plan = await _db.SponsorshipPlans.FindAsync(id);
        if (plan is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || !AdminInput.TryPrice(monthlyPrice, out var parsedMonthlyPrice) || parsedMonthlyPrice < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom et un prix mensuel valide sont obligatoires.", "Enter a name and a valid monthly price.");
            return RedirectToPage();
        }
        decimal? parsedYearlyPrice = null;
        if (!string.IsNullOrWhiteSpace(yearlyPrice))
        {
            if (!AdminInput.TryPrice(yearlyPrice, out var yearly) || yearly < 0)
            {
                TempData["Error"] = SiteText.Pick("Le prix annuel indiqué n'est pas valide.", "The annual price is not valid.");
                return RedirectToPage();
            }
            parsedYearlyPrice = yearly;
        }

        plan.Name = name.Trim();
        plan.NameEn = NullIfWhite(nameEn);
        plan.Subtitle = subtitle?.Trim() ?? "";
        plan.SubtitleEn = NullIfWhite(subtitleEn);
        plan.Description = _cleaner.Clean(description);
        plan.DescriptionEn = NullIfWhite(descriptionEn) is { } en ? _cleaner.Clean(en) : null;
        plan.MonthlyPrice = parsedMonthlyPrice;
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
        TempData["Message"] = SiteText.Pick($"La formule « {plan.Name} » est enregistrée.", $"Plan ‘{SiteText.Pick(plan.Name, plan.NameEn)}’ saved.");
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Plans = await _db.SponsorshipPlans.AsNoTracking().Include(p => p.Media)
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        ShopEnabled = (await _shop.GetAsync()).Enabled;
        var paypal = await _integrations.GetPayPalAsync();
        PayPalReady = paypal.Enabled && paypal.IsConfigured;
        PayPalLive = paypal.IsLive;
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
