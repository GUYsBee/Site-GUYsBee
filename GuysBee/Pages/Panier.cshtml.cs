using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Pages;

public record CartGift(string Name, string Source, string? Photo);

public class PanierModel : PageModel
{
    private readonly CartService _cart;
    private readonly ShopSettings _shop;
    private readonly LoyaltyService _loyalty;

    public PanierModel(CartService cart, ShopSettings shop, LoyaltyService loyalty)
    {
        _cart = cart;
        _shop = shop;
        _loyalty = loyalty;
    }

    public List<CartItem> Items { get; private set; } = new();
    public decimal Total => Items.Sum(i => i.LineTotal);
    public bool HasPhysicalItems => Items.Any(i => i.IsPhysical);
    public LoyaltyOutcome Loyalty { get; private set; } = LoyaltyOutcome.None;

    /// <summary>Cadeaux débloqués, affichés comme des lignes offertes du panier.</summary>
    public IReadOnlyList<CartGift> CartGifts => Loyalty.Tracks.SelectMany(track => track.Gifts.Select(gift => new CartGift(
        gift.Name,
        track.Key == "order"
            ? SiteText.Pick("Cadeau · ce panier", "Gift · this basket")
            : SiteText.Pick("Cadeau · vos commandes", "Gift · your orders"),
        gift.Media is { Status: not MediaStatus.Hidden, Kind: MediaKind.Image } media ? MediaUrls.Src(media, 480) : null)))
        .ToArray();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        Items = await _cart.LoadAsync();
        Loyalty = await _loyalty.EvaluateAsync(Items, User);
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(int variantId, int quantity = 1)
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        _cart.Add(variantId, Math.Max(quantity, 1));
        if (Request.Headers["X-Requested-With"] == "fetch")
        {
            return new JsonResult(new { count = _cart.Count, message = "Article ajouté au panier." });
        }
        TempData["CartMessage"] = "Article ajouté au panier.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSponsorshipAsync(int planId, int quantity = 1)
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        if (!await _cart.AddSponsorshipAsync(planId, Math.Max(quantity, 1))) return NotFound();
        if (Request.Headers["X-Requested-With"] == "fetch")
        {
            return new JsonResult(new { count = _cart.Count, message = "Formule de parrainage ajoutée au panier." });
        }
        TempData["CartMessage"] = "Formule de parrainage ajoutée au panier.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(string key, int quantity)
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        _cart.SetQuantity(key, quantity);
        return await CartResultAsync(key);
    }

    public async Task<IActionResult> OnPostRemoveAsync(string key)
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        _cart.SetQuantity(key, 0);
        return await CartResultAsync(key);
    }

    private async Task<IActionResult> CartResultAsync(string key)
    {
        if (Request.Headers["X-Requested-With"] != "fetch") return RedirectToPage();
        Items = await _cart.LoadAsync();
        Loyalty = await _loyalty.EvaluateAsync(Items, User);
        var line = Items.FirstOrDefault(i => i.Key == key);
        return new JsonResult(new
        {
            count = _cart.Count,
            empty = Items.Count == 0,
            quantity = line?.Quantity ?? 0,
            lineTotal = (line?.LineTotal ?? 0).ToString("0.00") + " €",
            total = Total.ToString("0.00") + " €",
            loyalty = Loyalty.Displays.Select(t => new { scope = t.Key, summary = t.Summary, bee = t.Bee }),
            gifts = CartGifts
        });
    }
}
