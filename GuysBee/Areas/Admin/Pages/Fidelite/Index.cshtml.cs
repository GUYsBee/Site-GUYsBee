using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Fidelite;

/// <summary>Formulaire d'un cadeau : ajout quand <see cref="Gift"/> est nul.</summary>
public record GiftForm(string Id, LoyaltyGift? Gift, IReadOnlyList<ProductVariant> Variants, IReadOnlyList<MediaAsset> Photos,
    LoyaltyScope Scope);

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly LoyaltyService _loyalty;
    private readonly ShopSettings _shop;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;

    public IndexModel(AppDbContext db, LoyaltyService loyalty, ShopSettings shop, MediaService media, IHtmlCleaner cleaner)
    {
        _db = db;
        _loyalty = loyalty;
        _shop = shop;
        _media = media;
        _cleaner = cleaner;
    }

    public bool Enabled { get; private set; }
    public bool AccountsEnabled { get; private set; }
    public int? PublicPageId { get; private set; }
    public bool PublicPagePublished { get; private set; }
    public List<LoyaltyGift> Gifts { get; private set; } = new();
    public List<ProductVariant> Variants { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();
    [BindProperty] public LoyaltyPageSettings PageSettings { get; set; } = new();

    [BindProperty(SupportsGet = true)] public string? TestAmount { get; set; }
    [BindProperty(SupportsGet = true)] public string? TestPaid { get; set; }
    [BindProperty(SupportsGet = true)] public string? TestOrders { get; set; }
    public string? PreviewError { get; private set; }
    public LoyaltyOutcome? PreviewResult { get; private set; }

    public async Task OnGetAsync()
    {
        PageSettings = await LoyaltyPageSettings.LoadAsync(_db);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        Enabled = await _loyalty.IsSwitchedOnAsync();
        AccountsEnabled = (await _shop.GetAsync()).AccountsEnabled;
        var publicPage = await _db.ContentPages.AsNoTracking()
            .Where(p => p.Key == "fidelite").Select(p => new { p.Id, p.IsPublished }).FirstOrDefaultAsync();
        PublicPageId = publicPage?.Id;
        PublicPagePublished = publicPage?.IsPublished == true;
        Gifts = await _loyalty.LoadGiftsAsync();
        Variants = (await _db.ProductVariants.AsNoTracking().Include(v => v.Product).ToListAsync())
            .OrderBy(v => v.Product!.SortOrder).ThenBy(v => v.Product!.Name).ThenBy(v => v.ShippingWeightGrams).ToList();
        Photos = await AdminPhoto.LibraryAsync(_db);
        if (TestAmount is not null) Preview();
    }

    public async Task<IActionResult> OnPostSavePageAsync()
    {
        if (!PageSettings.HasValidBlockOrder())
            ModelState.AddModelError("PageSettings", SiteText.Pick(
                "Donnez à chaque bloc une position différente, de 1 à 4.",
                "Give each block a different position from 1 to 4."));
        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }
        PageSettings.OrderGroupText = _cleaner.Clean(PageSettings.OrderGroupText);
        PageSettings.OrderGroupTextEn = _cleaner.Clean(PageSettings.OrderGroupTextEn);
        PageSettings.TotalGroupText = _cleaner.Clean(PageSettings.TotalGroupText);
        PageSettings.TotalGroupTextEn = _cleaner.Clean(PageSettings.TotalGroupTextEn);
        PageSettings.GameIntro = _cleaner.Clean(PageSettings.GameIntro);
        PageSettings.GameIntroEn = _cleaner.Clean(PageSettings.GameIntroEn);
        PageSettings.Step1Text = _cleaner.Clean(PageSettings.Step1Text);
        PageSettings.Step1TextEn = _cleaner.Clean(PageSettings.Step1TextEn);
        PageSettings.Step2Text = _cleaner.Clean(PageSettings.Step2Text);
        PageSettings.Step2TextEn = _cleaner.Clean(PageSettings.Step2TextEn);
        PageSettings.Step3Text = _cleaner.Clean(PageSettings.Step3Text);
        PageSettings.Step3TextEn = _cleaner.Clean(PageSettings.Step3TextEn);
        await LoyaltyPageSettings.SaveAsync(_db, PageSettings);
        TempData["Message"] = SiteText.Pick("Présentation de la page enregistrée.", "Page presentation saved.");
        return RedirectToPage();
    }

    private void Preview()
    {
        var orders = 0;
        var paid = 0m;
        if (!AdminInput.TryPrice(TestAmount, out var amount)
            || (!string.IsNullOrWhiteSpace(TestPaid) && !AdminInput.TryPrice(TestPaid, out paid))
            || (!string.IsNullOrWhiteSpace(TestOrders) && !AdminInput.TryCount(TestOrders, out orders)))
        {
            PreviewError = SiteText.Pick("Indiquez des montants (ex. 45) et un nombre de commandes (ex. 2).", "Enter amounts (e.g. 45) and a number of orders (e.g. 2).");
            return;
        }
        var offers = Gifts.Where(g => g.IsActive).Select(g => LoyaltyService.ToOffer(g)).OfType<LoyaltyOffer>().ToList();
        var eligibleTotalOffers = offers.Where(o => o.Scope == LoyaltyScope.AllOrders && o.MinPreviousOrders <= orders).ToList();
        var finalAmount = eligibleTotalOffers.Select(o => o.MinAmount).DefaultIfEmpty(0m).Max();
        if (paid >= finalAmount && finalAmount > 0) paid = 0m;
        // L'essai suppose que les cadeaux cumulés atteints dans le cycle en cours ont été remis.
        var received = eligibleTotalOffers.Where(o => o.MinAmount <= paid).Select(o => o.Id).ToHashSet();
        PreviewResult = LoyaltyRules.Evaluate(offers, amount, orders, signedIn: true, paid, received);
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
        string? name, string? nameEn, bool isActive, int? mediaId, IFormFile? photo, LoyaltyScope scope)
    {
        var gift = id is null ? new LoyaltyGift() : await _db.LoyaltyGifts.FindAsync(id);
        if (gift is null) return NotFound();

        if (!Enum.IsDefined(scope))
            return Fail(SiteText.Pick("Choisissez sur quoi porte le cadeau.", "Choose what the gift applies to."));
        if (!AdminInput.TryPrice(minAmount, out var amount) || amount <= 0)
            return Fail(SiteText.Pick("Indiquez le montant d'achats à atteindre (ex. 50).", "Enter the purchase amount to reach (e.g. 50)."));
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

        gift.Scope = scope;
        gift.MinAmount = amount;
        gift.MinPreviousOrders = orders;
        gift.ProductVariantId = variantId;
        gift.IsActive = isActive;
        if (id is null) _db.LoyaltyGifts.Add(gift);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Cadeau enregistré.", "Gift saved.");
        return RedirectToPage();
    }

    /// <summary>Change le type d'un cadeau, ou de tous les cadeaux de l'autre type si <paramref name="id"/> est nul.</summary>
    public async Task<IActionResult> OnPostMoveAsync(int? id, LoyaltyScope? scope)
    {
        if (scope is not { } target || !Enum.IsDefined(target)) return BadRequest();
        var gifts = await _db.LoyaltyGifts.Where(g => g.Scope != target && (id == null || g.Id == id)).ToListAsync();
        foreach (var gift in gifts) gift.Scope = target;
        await _db.SaveChangesAsync();

        var list = target == LoyaltyScope.SingleOrder
            ? SiteText.Pick("Cadeaux sur une commande", "Gifts for one order")
            : SiteText.Pick("Cadeaux sur l’ensemble des commandes", "Gifts for all orders");
        TempData["Message"] = gifts.Count > 1
            ? SiteText.Pick($"{gifts.Count} cadeaux déplacés dans « {list} ».", $"{gifts.Count} gifts moved to ‘{list}’.")
            : SiteText.Pick($"Cadeau déplacé dans « {list} ».", $"Gift moved to ‘{list}’.");
        return RedirectToPage(null, null, null, target == LoyaltyScope.SingleOrder ? "cadeaux-commande" : "cadeaux-cumul");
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
