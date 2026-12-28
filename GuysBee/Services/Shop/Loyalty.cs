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
/// <param name="Spare">Exemplaires encore disponibles une fois le panier servi.</param>
public record LoyaltyOffer(int Id, decimal MinAmount, int MinPreviousOrders, string Name,
    int? VariantId = null, int WeightGrams = 0, MediaAsset? Media = null,
    LoyaltyScope Scope = LoyaltyScope.AllOrders, int Spare = int.MaxValue);

public record LoyaltyHive(string TierKey, string Name, string Threshold, string State, string Status);

public record LoyaltyBee(int Step, int Filled, IReadOnlyList<LoyaltyHive> Hives, string? Total = null,
    LoyaltyScope Scope = LoyaltyScope.AllOrders)
{
    public const int Parts = 6;
    public bool Complete => Step == Parts;

    // Paliers d'une commande : rucher. Paliers cumulés : chemin de ruches.
    private bool Hive => Scope == LoyaltyScope.SingleOrder;

    public string Title => Hive
        ? Complete
            ? SiteText.Pick("Bzz ! Votre rucher est complet", "Buzz! Your apiary is full")
            : SiteText.Pick("Le rucher de cette commande", "This order’s apiary")
        : Complete
            ? SiteText.Pick("Bzz ! Vous devenez la reine abeille", "Buzz! You’re now the queen bee")
            : SiteText.Pick("Programme de fidélité", "Loyalty programme");

    public string Progress => SiteText.Pick(
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "ruche peuplée" : "ruches peuplées")}",
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "hive filled" : "hives filled")}");

    public static int Toward(decimal amount, decimal target) =>
        amount >= target ? Parts
        : amount <= 0 ? 0
        : Math.Clamp((int)(amount * Parts / target), 1, Parts - 1);
}

/// <summary>Avancement d'un des deux types de paliers.</summary>
/// <param name="Amount">Montant mesuré : le panier, ou le panier et les commandes déjà payées (<paramref name="Paid"/>).</param>
public record LoyaltyResult(bool SignedIn, IReadOnlyList<LoyaltyOffer> Tiers, decimal Amount, decimal Paid = 0m,
    LoyaltyScope Scope = LoyaltyScope.AllOrders)
{
    private bool SingleOrder => Scope == LoyaltyScope.SingleOrder;
    public string Key => SingleOrder ? "order" : "total";
    /// <summary>Vrai hors panier (Mon compte) : seuls les achats payés comptent et le cadeau vise la prochaine commande.</summary>
    public bool Upcoming { get; init; }

    private string? TotalText => !SignedIn || SingleOrder ? null
        : Upcoming
            ? SiteText.Pick($"Achats payés : {Amount:0.00} €", $"Paid purchases: {Amount:0.00} €")
        : Paid > 0
            ? SiteText.Pick($"Vos achats : {Amount:0.00} € (dont {Paid:0.00} € payés)",
                $"Your purchases: {Amount:0.00} € ({Paid:0.00} € paid)")
            : SiteText.Pick($"Vos achats : {Amount:0.00} €", $"Your purchases: {Amount:0.00} €");

    /// <summary>Paliers cumulés dont le client a déjà reçu le cadeau.</summary>
    public IReadOnlySet<int> Received { get; init; } = new HashSet<int>();
    /// <summary>Cadeaux à joindre : tous les paliers atteints, hors cadeaux cumulés déjà reçus.</summary>
    public IReadOnlyList<LoyaltyOffer> Gifts { get; init; } = [];
    public IReadOnlyList<LoyaltyOffer> Reached => Tiers.Where(t => t.MinAmount <= Amount).ToArray();
    public LoyaltyOffer? Next => Tiers.FirstOrDefault(t => t.MinAmount > Amount && !Received.Contains(t.Id));

    public LoyaltyBee? Bee
    {
        get
        {
            if (Tiers.Count == 0) return null;
            var filled = Reached.Count;
            var start = filled == 0 ? 0m : Tiers[filled - 1].MinAmount;
            var step = filled == Tiers.Count ? LoyaltyBee.Parts
                : LoyaltyBee.Toward(Amount - start, Tiers[filled].MinAmount - start);
            var hives = Tiers.Select((tier, i) => new LoyaltyHive(tier.MinAmount.ToString("G29", CultureInfo.InvariantCulture), tier.Name,
                Threshold(tier.MinAmount),
                i < filled ? "filled" : i == filled ? "next" : "locked",
                i < filled ? FilledStatus(tier)
                    : i == filled ? SiteText.Pick("Prochaine ruche", "Next hive")
                    : SiteText.Pick("À peupler", "To fill"))).ToArray();
            return new LoyaltyBee(step, filled, hives, TotalText, Scope);
        }
    }

    private string FilledStatus(LoyaltyOffer tier) =>
        SingleOrder || !SignedIn ? SiteText.Pick("Peuplée", "Filled")
        : Received.Contains(tier.Id) ? SiteText.Pick("Déjà reçu", "Already received")
        : Upcoming ? SiteText.Pick("À recevoir", "Coming")
        : SiteText.Pick("Offert", "Free");

    // Sur le chemin, les montants ronds s'écrivent sans centimes pour tenir sous les ruches.
    private string Threshold(decimal amount)
    {
        var text = amount.ToString(!SingleOrder && amount % 1 == 0 ? "0" : "0.00");
        return SiteText.Pick($"Dès {text} €", $"From {text} €");
    }

    private static string Names(IEnumerable<LoyaltyOffer> offers) => string.Join(" + ", offers.Select(o => o.Name));

    public string? GiftText
    {
        get
        {
            if (Gifts.Count == 0) return null;
            var names = Names(Gifts);
            var many = Gifts.Count > 1;
            var french = many ? "Cadeaux offerts" : "Cadeau offert";
            var english = many ? "Free gifts" : "Free gift";
            return Upcoming
                ? SiteText.Pick($"Offert à votre prochaine commande : {names}", $"Free with your next order: {names}")
                : SingleOrder
                    ? SiteText.Pick($"{french} sur cette commande : {names}", $"{english} on this order: {names}")
                    : SiteText.Pick($"{french} : {names}", $"{english}: {names}");
        }
    }

    public string? NextText
    {
        get
        {
            var reached = Reached;
            var next = Next;
            var signIn = SignedIn ? null : reached.Count > 0
                ? SiteText.Pick($"Connectez-vous pour recevoir « {Names(reached)} » en cadeau.",
                    $"Sign in to get ‘{Names(reached)}’ for free.")
                : next is null ? null
                : SingleOrder
                    ? SiteText.Pick("Connectez-vous pour profiter des cadeaux sur votre commande.", "Sign in to claim gifts on your order.")
                    : SiteText.Pick("Connectez-vous pour profiter des cadeaux fidélité : vos achats déjà payés comptent aussi.",
                        "Sign in to claim your loyalty gifts: your past purchases count too.");
            if (next is null) return signIn;
            var remaining = next.MinAmount - Amount;
            var progress = SingleOrder
                ? reached.Count == 0
                    ? SiteText.Pick($"Encore {remaining:0.00} € de produits dans ce panier pour peupler la première ruche et débloquer « {next.Name} ».",
                        $"Spend {remaining:0.00} € more in this basket to fill your first hive and unlock ‘{next.Name}’.")
                    : SiteText.Pick($"Encore {remaining:0.00} € de produits dans ce panier pour peupler la prochaine ruche et recevoir aussi « {next.Name} ».",
                        $"Spend {remaining:0.00} € more in this basket to fill the next hive and also get ‘{next.Name}’.")
                : reached.Count == 0
                    ? SiteText.Pick($"Encore {remaining:0.00} € d’achats pour débloquer « {next.Name} ».",
                        $"Spend {remaining:0.00} € more to unlock ‘{next.Name}’.")
                    : SiteText.Pick($"Encore {remaining:0.00} € d’achats pour obtenir aussi « {next.Name} ».",
                        $"Spend {remaining:0.00} € more to also get ‘{next.Name}’.");
            return signIn is null ? progress : $"{progress} {signIn}";
        }
    }
}

/// <summary>Les deux types de cadeaux d'un même panier : sur la commande et sur l'ensemble des commandes.</summary>
public record LoyaltyOutcome(LoyaltyResult Order, LoyaltyResult Total)
{
    public static readonly LoyaltyOutcome None = new(
        new LoyaltyResult(false, [], 0m, Scope: LoyaltyScope.SingleOrder), new LoyaltyResult(false, [], 0m));

    public IReadOnlyList<LoyaltyResult> Tracks => [Order, Total];
    public IReadOnlyList<LoyaltyOffer> Gifts => Tracks.SelectMany(t => t.Gifts).ToArray();
}

public static class LoyaltyRules
{
    /// <param name="received">Cadeaux cumulés déjà reçus : chacun n'est offert qu'une fois.</param>
    public static LoyaltyOutcome Evaluate(IEnumerable<LoyaltyOffer> offers, decimal cartAmount, int previousOrders,
        bool signedIn, decimal paidAmount = 0m, IReadOnlySet<int>? received = null)
    {
        var eligible = offers.Where(o => o.MinPreviousOrders <= previousOrders).ToList();
        // Exemplaires déjà promis : plusieurs paliers peuvent offrir le même produit.
        var reserved = new Dictionary<int, int>();
        bool Reserve(LoyaltyOffer offer)
        {
            if (offer.VariantId is not { } variant) return true;
            var used = reserved.GetValueOrDefault(variant);
            if (used >= offer.Spare) return false;
            reserved[variant] = used + 1;
            return true;
        }

        LoyaltyResult Track(LoyaltyScope scope, decimal amount, decimal paid)
        {
            var result = new LoyaltyResult(signedIn, Tiers(eligible, scope), amount, paid, scope);
            if (scope == LoyaltyScope.AllOrders && received is not null) result = result with { Received = received };
            return signedIn
                ? result with { Gifts = result.Reached.Where(t => !result.Received.Contains(t.Id) && Reserve(t)).ToArray() }
                : result;
        }

        var order = Track(LoyaltyScope.SingleOrder, cartAmount, 0m);
        return new LoyaltyOutcome(order, Track(LoyaltyScope.AllOrders, paidAmount + cartAmount, paidAmount));
    }

    private static LoyaltyOffer[] Tiers(IEnumerable<LoyaltyOffer> offers, LoyaltyScope scope) =>
        offers.Where(o => o.Scope == scope)
            .GroupBy(o => o.MinAmount)
            .OrderBy(group => group.Key)
            .Select(group => group.OrderByDescending(o => o.MinPreviousOrders).ThenBy(o => o.Id).First())
            .ToArray();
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

    public async Task<LoyaltyOutcome> EvaluateAsync(IReadOnlyList<CartItem> items, ClaimsPrincipal user)
    {
        var physical = items.Where(i => i.IsPhysical).ToList();
        if (physical.Count == 0 || !(await _shop.GetAsync()).AccountsEnabled || !await IsSwitchedOnAsync())
            return LoyaltyOutcome.None;

        var inCart = physical.GroupBy(i => i.VariantId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var offers = (await LoadGiftsAsync()).Where(g => g.IsActive)
            .Select(g => ToOffer(g, g.ProductVariantId is { } id ? inCart.GetValueOrDefault(id) : 0))
            .OfType<LoyaltyOffer>().ToList();
        var amount = physical.Sum(i => i.LineTotal);

        var userId = SignedInId(user);
        if (userId is null) return LoyaltyRules.Evaluate(offers, amount, 0, signedIn: false);

        var (orders, paid) = await PaidHistoryAsync(userId);
        return LoyaltyRules.Evaluate(offers, amount, orders, signedIn: true, paid, await ReceivedGiftsAsync(userId));
    }

    /// <summary>Paliers cumulés d'un client connecté, hors panier. Nul si le programme n'a rien à lui montrer.</summary>
    public async Task<LoyaltyResult?> JourneyAsync(ClaimsPrincipal user)
    {
        var userId = SignedInId(user);
        if (userId is null || !(await _shop.GetAsync()).AccountsEnabled || !await IsSwitchedOnAsync()) return null;

        var offers = (await LoadGiftsAsync()).Where(g => g.IsActive).Select(g => ToOffer(g)).OfType<LoyaltyOffer>();
        var (orders, paid) = await PaidHistoryAsync(userId);
        var total = LoyaltyRules.Evaluate(offers, 0m, orders, signedIn: true, paid, await ReceivedGiftsAsync(userId)).Total;
        return total.Tiers.Count == 0 ? null : total with { Upcoming = true };
    }

    // Une commande en attente réserve déjà son cadeau ; annulée ou remboursée, elle le libère.
    private async Task<HashSet<int>> ReceivedGiftsAsync(string userId) =>
        (await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .SelectMany(o => o.Lines)
            .Where(l => l.LoyaltyGiftId != null)
            .Select(l => l.LoyaltyGiftId!.Value)
            .ToListAsync()).ToHashSet();

    private static string? SignedInId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private async Task<(int Orders, decimal Paid)> PaidHistoryAsync(string userId)
    {
        // Seules les lignes de produits portent une variante : animations et parrainages sont exclus.
        var paidOrders = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId && Accounting.PaidStatuses.Contains(o.Status))
            .Select(o => o.Lines.Where(l => l.ProductVariantId != null).Select(l => new { l.UnitPrice, l.Quantity }).ToList())
            .ToListAsync();
        // Somme en mémoire : SQLite n'additionne pas les montants enregistrés en texte.
        return (paidOrders.Count, paidOrders.SelectMany(lines => lines).Sum(l => l.UnitPrice * l.Quantity));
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
                variant.Id, variant.ShippingWeightGrams, product.MainMedia, gift.Scope, variant.Stock - quantityInCart);
        }

        return string.IsNullOrWhiteSpace(gift.Name)
            ? null
            : new LoyaltyOffer(gift.Id, gift.MinAmount, gift.MinPreviousOrders,
                SiteText.Pick(gift.Name, gift.NameEn), Media: gift.Media, Scope: gift.Scope);
    }
}
