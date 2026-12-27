using System.Globalization;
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

public record LoyaltyHive(string TierKey, string Name, string Threshold, string State, string Status);

public record LoyaltyBee(int Step, int Filled, IReadOnlyList<LoyaltyHive> Hives)
{
    public const int Parts = 6;
    public bool Complete => Step == Parts;

    public string Title => Complete
        ? SiteText.Pick("Bzz ! Votre rucher est complet", "Buzz! Your apiary is full")
        : SiteText.Pick("Votre rucher de fidélité", "Your rewards apiary");

    public string Progress => SiteText.Pick(
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "ruche peuplée" : "ruches peuplées")}",
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "hive filled" : "hives filled")}");

    public static int Toward(decimal amount, decimal target) =>
        amount >= target ? Parts
        : amount <= 0 ? 0
        : Math.Clamp((int)(amount * Parts / target), 1, Parts - 1);
}

public record LoyaltyResult(bool SignedIn, IReadOnlyList<LoyaltyOffer> Tiers, decimal Amount)
{
    public static readonly LoyaltyResult None = new(false, [], 0m);

    private LoyaltyOffer? Reached => Tiers.LastOrDefault(t => t.MinAmount <= Amount);
    public LoyaltyOffer? Gift => SignedIn ? Reached : null;
    public LoyaltyOffer? Next => Tiers.FirstOrDefault(t => t.MinAmount > Amount);

    public LoyaltyBee? Bee
    {
        get
        {
            if (Tiers.Count == 0) return null;
            var filled = Tiers.Count(t => t.MinAmount <= Amount);
            var start = filled == 0 ? 0m : Tiers[filled - 1].MinAmount;
            var step = filled == Tiers.Count ? LoyaltyBee.Parts
                : LoyaltyBee.Toward(Amount - start, Tiers[filled].MinAmount - start);
            var hives = Tiers.Select((tier, i) => new LoyaltyHive(tier.MinAmount.ToString("G29", CultureInfo.InvariantCulture), tier.Name,
                SiteText.Pick($"Dès {tier.MinAmount:0.00} €", $"From {tier.MinAmount:0.00} €"),
                i < filled ? "filled" : i == filled ? "next" : "locked",
                i < filled ? SiteText.Pick("Habitée", "Filled")
                    : i == filled ? SiteText.Pick("Prochaine ruche", "Next hive")
                    : SiteText.Pick("À peupler", "To fill"))).ToArray();
            return new LoyaltyBee(step, filled, hives);
        }
    }

    public string? GiftText => Gift is null
        ? null
        : SiteText.Pick($"Cadeau fidélité offert : {Gift.Name}", $"Free loyalty gift: {Gift.Name}");

    public string? NextText
    {
        get
        {
            var reached = Reached;
            var next = Next;
            var signIn = SignedIn ? null : reached is not null
                ? SiteText.Pick($"Connectez-vous pour recevoir « {reached.Name} » en cadeau.",
                    $"Sign in to get ‘{reached.Name}’ for free.")
                : next is not null ? SiteText.Pick("Connectez-vous pour profiter des cadeaux fidélité.",
                    "Sign in to claim your loyalty gifts.") : null;
            if (next is null) return signIn;
            var remaining = next.MinAmount - Amount;
            var progress = reached is null
                ? SiteText.Pick($"Encore {remaining:0.00} € de produits pour peupler la première ruche et débloquer « {next.Name} ».",
                    $"Spend {remaining:0.00} € more on products to fill your first hive and unlock ‘{next.Name}’.")
                : SiteText.Pick($"Encore {remaining:0.00} € de produits pour peupler la prochaine ruche et recevoir « {next.Name} » à la place.",
                    $"Spend {remaining:0.00} € more on products to fill the next hive and get ‘{next.Name}’ instead.");
            return signIn is null ? progress : $"{progress} {signIn}";
        }
    }
}

public static class LoyaltyRules
{
    public static LoyaltyResult Evaluate(IEnumerable<LoyaltyOffer> offers, decimal amount, int previousOrders, bool signedIn)
    {
        var tiers = offers.Where(o => o.MinPreviousOrders <= previousOrders)
            .GroupBy(o => o.MinAmount)
            .OrderBy(group => group.Key)
            .Select(group => group.OrderByDescending(o => o.MinPreviousOrders).ThenBy(o => o.Id).First())
            .ToArray();
        return new LoyaltyResult(signedIn, tiers, amount);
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
        if (userId is null) return LoyaltyRules.Evaluate(offers, amount, 0, signedIn: false);

        var previous = await _db.Orders.CountAsync(o => o.UserId == userId && Accounting.PaidStatuses.Contains(o.Status));
        return LoyaltyRules.Evaluate(offers, amount, previous, signedIn: true);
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
