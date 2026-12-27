using System.Security.Claims;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services.Shop;

public static class LoyaltyKeys
{
    public const string Enabled = "loyalty.enabled";
}

/// <summary>Cadeau réellement distribuable : produit en stock ou cadeau personnalisé nommé.</summary>
public record LoyaltyOffer(int Id, decimal MinAmount, int MinPreviousOrders, string Name,
    int? VariantId = null, int WeightGrams = 0, MediaAsset? Media = null);

/// <summary>Abeille à compléter : elle gagne des pièces à mesure que le panier approche du premier cadeau.</summary>
public record LoyaltyBee(int Step)
{
    public const int Parts = 6;
    public bool Complete => Step == Parts;

    public string Title => Complete
        ? SiteText.Pick("Bzz ! Votre abeille est complète", "Buzz! Your bee is complete")
        : SiteText.Pick("Complétez votre abeille", "Complete your bee");

    public string Progress => SiteText.Pick($"{Step} pièce(s) sur {Parts}", $"{Step} of {Parts} pieces");

    /// <summary>Complète seulement une fois le montant atteint ; au moins une pièce dès le premier euro.</summary>
    public static LoyaltyBee Toward(decimal amount, decimal target) => new(
        amount >= target ? Parts
        : amount <= 0 ? 0
        : Math.Clamp((int)(amount * Parts / target), 1, Parts - 1));
}

public record LoyaltyResult(bool SignedIn, LoyaltyOffer? Gift, LoyaltyOffer? Next, decimal Amount)
{
    public static readonly LoyaltyResult None = new(false, null, null, 0m);

    public LoyaltyBee? Bee => Gift is not null ? new LoyaltyBee(LoyaltyBee.Parts)
        : Next is not null ? LoyaltyBee.Toward(Amount, Next.MinAmount)
        : null;

    public string? GiftText => Gift is null
        ? null
        : SiteText.Pick($"Cadeau fidélité offert : {Gift.Name}", $"Free loyalty gift: {Gift.Name}");

    public string? NextText => Next is null
        ? null
        : !SignedIn
            ? Amount >= Next.MinAmount
                ? SiteText.Pick($"Connectez-vous pour recevoir « {Next.Name} » offert.",
                    $"Sign in to get ‘{Next.Name}’ for free.")
                : SiteText.Pick($"Connectez-vous pour recevoir « {Next.Name} » offert dès {Next.MinAmount:0.00} € de produits.",
                    $"Sign in to get ‘{Next.Name}’ free from {Next.MinAmount:0.00} € of products.")
            : Gift is null
                ? SiteText.Pick($"Plus que {Next.MinAmount - Amount:0.00} € de produits pour recevoir : {Next.Name}.",
                    $"Spend {Next.MinAmount - Amount:0.00} € more on products to get: {Next.Name}.")
                : SiteText.Pick($"Envie de mieux ? Encore {Next.MinAmount - Amount:0.00} € de produits pour recevoir à la place : {Next.Name}.",
                    $"Fancy more? Spend {Next.MinAmount - Amount:0.00} € more on products to get this instead: {Next.Name}.");
}

public static class LoyaltyRules
{
    /// <summary>Un seul cadeau : celui du palier le plus élevé atteint. <c>Next</c> est le palier suivant.</summary>
    public static (LoyaltyOffer? Gift, LoyaltyOffer? Next) Pick(IEnumerable<LoyaltyOffer> offers, decimal amount, int previousOrders)
    {
        var eligible = offers.Where(o => o.MinPreviousOrders <= previousOrders).ToList();
        var gift = eligible.Where(o => o.MinAmount <= amount)
            .OrderByDescending(o => o.MinAmount).ThenByDescending(o => o.MinPreviousOrders).ThenBy(o => o.Id)
            .FirstOrDefault();
        var next = eligible.Where(o => o.MinAmount > amount)
            .OrderBy(o => o.MinAmount).ThenByDescending(o => o.MinPreviousOrders).ThenBy(o => o.Id)
            .FirstOrDefault();
        return (gift, next);
    }
}

public class LoyaltyService
{
    private readonly AppDbContext _db;
    private readonly ShopSettings _shop;

    public LoyaltyService(AppDbContext db, ShopSettings shop)
    {
        _db = db;
        _shop = shop;
    }

    public async Task<bool> IsSwitchedOnAsync() =>
        await _db.SiteSettings.AsNoTracking().AnyAsync(s => s.Key == LoyaltyKeys.Enabled && s.Value == "1");

    public async Task<LoyaltyResult> EvaluateAsync(IReadOnlyList<CartItem> items, ClaimsPrincipal user)
    {
        var physical = items.Where(i => i.IsPhysical).ToList();
        if (physical.Count == 0 || !(await _shop.GetAsync()).AccountsEnabled || !await IsSwitchedOnAsync())
            return LoyaltyResult.None;

        var inCart = physical.GroupBy(i => i.VariantId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var offers = (await LoadGiftsAsync()).Where(g => g.IsActive)
            .Select(g => ToOffer(g, g.ProductVariantId is { } id ? inCart.GetValueOrDefault(id) : 0))
            .OfType<LoyaltyOffer>().ToList();
        var amount = physical.Sum(i => i.LineTotal);

        var userId = user.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        if (userId is null)
        {
            var first = offers.Where(o => o.MinPreviousOrders == 0).OrderBy(o => o.MinAmount).FirstOrDefault();
            return new LoyaltyResult(false, null, first, amount);
        }

        var previous = await _db.Orders.CountAsync(o => o.UserId == userId && Accounting.PaidStatuses.Contains(o.Status));
        var (gift, next) = LoyaltyRules.Pick(offers, amount, previous);
        return new LoyaltyResult(true, gift, next, amount);
    }

    public async Task<List<LoyaltyGift>> LoadGiftsAsync()
    {
        var gifts = await _db.LoyaltyGifts.AsNoTracking()
            .Include(g => g.Media)
            .Include(g => g.ProductVariant).ThenInclude(v => v!.Product).ThenInclude(p => p!.MainMedia)
            .ToListAsync();
        // Tri en mémoire : SQLite compare mal les montants enregistrés en texte.
        return gifts.OrderBy(g => g.MinAmount).ThenBy(g => g.MinPreviousOrders).ThenBy(g => g.Id).ToList();
    }

    /// <summary>Nul si le cadeau ne peut pas être remis (produit masqué ou stock insuffisant, nom manquant).</summary>
    public static LoyaltyOffer? ToOffer(LoyaltyGift gift, int quantityInCart = 0)
    {
        if (gift.ProductVariant is { Product: { } product } variant)
        {
            if (!variant.IsActive || !product.IsActive || variant.Stock <= quantityInCart) return null;
            var name = $"{SiteText.Pick(product.Name, product.NameEn)} - {SiteText.Pick(variant.Label, variant.LabelEn)}";
            return new LoyaltyOffer(gift.Id, gift.MinAmount, gift.MinPreviousOrders, name,
                variant.Id, variant.ShippingWeightGrams, product.MainMedia);
        }

        return string.IsNullOrWhiteSpace(gift.Name)
            ? null
            : new LoyaltyOffer(gift.Id, gift.MinAmount, gift.MinPreviousOrders,
                SiteText.Pick(gift.Name, gift.NameEn), Media: gift.Media);
    }
}
