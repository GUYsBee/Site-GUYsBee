using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Fidelite;

/// <summary>Formulaire d'un cadeau : ajout quand <see cref="Gift"/> est nul.</summary>
public record GiftForm(string Id, LoyaltyGift? Gift, IReadOnlyList<ProductVariant> Variants, IReadOnlyList<MediaAsset> Photos);

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly LoyaltyService _loyalty;
    private readonly ShopSettings _shop;
    private readonly MediaService _media;

    public IndexModel(AppDbContext db, LoyaltyService loyalty, ShopSettings shop, MediaService media)
    {
        _db = db;
        _loyalty = loyalty;
        _shop = shop;
        _media = media;
    }

    public bool Enabled { get; private set; }
    public bool AccountsEnabled { get; private set; }
    public List<LoyaltyGift> Gifts { get; private set; } = new();
    public List<ProductVariant> Variants { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();

    [BindProperty(SupportsGet = true)] public string? TestAmount { get; set; }
    [BindProperty(SupportsGet = true)] public string? TestOrders { get; set; }
    public string? PreviewError { get; private set; }
    public bool Previewed { get; private set; }
    public LoyaltyOffer? PreviewGift { get; private set; }
    public LoyaltyOffer? PreviewNext { get; private set; }
    public decimal PreviewAmount { get; private set; }

    public async Task OnGetAsync()
    {
        Enabled = await _loyalty.IsSwitchedOnAsync();
        AccountsEnabled = (await _shop.GetAsync()).AccountsEnabled;
        Gifts = await _loyalty.LoadGiftsAsync();
        Variants = (await _db.ProductVariants.AsNoTracking().Include(v => v.Product).ToListAsync())
            .OrderBy(v => v.Product!.SortOrder).ThenBy(v => v.Product!.Name).ThenBy(v => v.ShippingWeightGrams).ToList();
        Photos = await AdminPhoto.LibraryAsync(_db);
        if (TestAmount is not null) Preview();
    }

    private void Preview()
    {
        var orders = 0;
        if (!AdminInput.TryPrice(TestAmount, out var amount)
            || (!string.IsNullOrWhiteSpace(TestOrders) && !AdminInput.TryCount(TestOrders, out orders)))
        {
            PreviewError = SiteText.Pick("Indiquez un montant (ex. 45) et un nombre de commandes (ex. 2).", "Enter an amount (e.g. 45) and a number of orders (e.g. 2).");
            return;
        }
        var offers = Gifts.Where(g => g.IsActive).Select(g => LoyaltyService.ToOffer(g)).OfType<LoyaltyOffer>();
        (PreviewGift, PreviewNext) = LoyaltyRules.Pick(offers, amount, orders);
        PreviewAmount = amount;
        Previewed = true;
    }

    public async Task<IActionResult> OnPostToggleAsync(bool enabled)
    {
        var setting = await _db.SiteSettings.FirstOrDefaultAsync(s => s.Key == LoyaltyKeys.Enabled);
        if (setting is null) _db.SiteSettings.Add(setting = new SiteSetting { Key = LoyaltyKeys.Enabled });
        setting.Value = enabled ? "1" : "0";
        await _db.SaveChangesAsync();
        TempData["Message"] = enabled
            ? SiteText.Pick("Programme de fidélité activé.", "Loyalty programme switched on.")
            : SiteText.Pick("Programme de fidélité désactivé.", "Loyalty programme switched off.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? id, string? minAmount, string? minOrders, int? variantId,
        string? name, string? nameEn, bool isActive, int? mediaId, IFormFile? photo)
    {
        var gift = id is null ? new LoyaltyGift() : await _db.LoyaltyGifts.FindAsync(id);
        if (gift is null) return NotFound();

        if (!AdminInput.TryPrice(minAmount, out var amount) || amount <= 0)
            return Fail(SiteText.Pick("Indiquez le montant du panier à atteindre (ex. 30).", "Enter the basket amount to reach (e.g. 30)."));
        var orders = 0;
        if (!string.IsNullOrWhiteSpace(minOrders) && !AdminInput.TryCount(minOrders, out orders))
            return Fail(SiteText.Pick("Le nombre de commandes doit être un nombre entier.", "The number of orders must be a whole number."));

        if (variantId is not null)
        {
            if (!await _db.ProductVariants.AnyAsync(v => v.Id == variantId))
                return Fail(SiteText.Pick("Le produit choisi n'existe plus.", "The selected product no longer exists."));
            gift.Name = "";
            gift.NameEn = null;
            gift.MediaId = null;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(name))
                return Fail(SiteText.Pick("Choisissez un produit ou donnez un nom à votre cadeau.", "Pick a product or give your gift a name."));
            var (newMedia, error) = await AdminPhoto.ResolveAsync(_db, _media, photo, mediaId);
            if (error is not null) return Fail(error);
            gift.Name = name.Trim();
            gift.NameEn = string.IsNullOrWhiteSpace(nameEn) ? null : nameEn.Trim();
            gift.MediaId = newMedia;
        }

        gift.MinAmount = amount;
        gift.MinPreviousOrders = orders;
        gift.ProductVariantId = variantId;
        gift.IsActive = isActive;
        if (id is null) _db.LoyaltyGifts.Add(gift);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Cadeau enregistré.", "Gift saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var gift = await _db.LoyaltyGifts.FindAsync(id);
        if (gift is not null)
        {
            _db.LoyaltyGifts.Remove(gift);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Cadeau supprimé.", "Gift deleted.");
        }
        return RedirectToPage();
    }

    private IActionResult Fail(string message)
    {
        TempData["Error"] = message;
        return RedirectToPage();
    }
}
