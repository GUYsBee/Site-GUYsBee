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

public record LoyaltyHive(string TierKey, string Name, string Threshold, string State, string Status, int Step = 0);

public record LoyaltyBee(int Step, int Filled, IReadOnlyList<LoyaltyHive> Hives)
{
    public const int Parts = 6;
    public bool Complete => Step == Parts;

    // Titre et compteur du rucher d'une commande (récapitulatif du panier).
    public string Title => Complete
        ? SiteText.Pick("Bzz ! Votre rucher est complet", "Buzz! Your apiary is full")
        : SiteText.Pick("Le rucher de cette commande", "This order’s apiary");

    public string Progress => SiteText.Pick(
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "ruche peuplée" : "ruches peuplées")}",
        $"{Filled} / {Hives.Count} {(Hives.Count == 1 ? "hive filled" : "hives filled")}");

    public static int Toward(decimal amount, decimal target) =>
        amount >= target ? Parts
        : amount <= 0 ? 0
        : Math.Clamp((int)(amount * Parts / target), 1, Parts - 1);
}

/// <summary>Avancement d'un des deux types de paliers.</summary>
/// <param name="Amount">Montant mesuré : le panier, ou le panier et les commandes déjà payées.</param>
public record LoyaltyResult(bool SignedIn, IReadOnlyList<LoyaltyOffer> Tiers, decimal Amount,
    LoyaltyScope Scope = LoyaltyScope.AllOrders)
{
    private bool SingleOrder => Scope == LoyaltyScope.SingleOrder;
    public string? DisplayKey { get; init; }
    public string Key => DisplayKey ?? (SingleOrder ? "order" : "total");
    /// <summary>Vrai hors panier (Mon compte) : seuls les achats payés comptent et le cadeau vise la prochaine commande.</summary>
    public bool Upcoming { get; init; }

    /// <summary>Paliers cumulés dont le client a déjà reçu le cadeau pendant ce cycle.</summary>
    public IReadOnlySet<int> Received { get; init; } = new HashSet<int>();
    /// <summary>Cadeaux à joindre : tous les paliers atteints, hors cadeaux cumulés déjà reçus.</summary>
    public IReadOnlyList<LoyaltyOffer> Gifts { get; init; } = [];
    public IReadOnlyList<LoyaltyOffer> Reached => Tiers.Where(t => t.MinAmount <= Amount).ToArray();
    public LoyaltyOffer? Next => Tiers.FirstOrDefault(t => t.MinAmount > Amount && !Received.Contains(t.Id));
    public LoyaltyBee? BeeOverride { get; init; }

    public LoyaltyBee? Bee
    {
        get
        {
            if (BeeOverride is not null) return BeeOverride;
            if (Tiers.Count == 0) return null;
            var filled = Reached.Count;
            var start = filled == 0 ? 0m : Tiers[filled - 1].MinAmount;
            var step = filled == Tiers.Count ? LoyaltyBee.Parts
                : LoyaltyBee.Toward(Amount - start, Tiers[filled].MinAmount - start);
            var hives = Tiers.Select((tier, i) => new LoyaltyHive($"{Key}-{tier.Id}", tier.Name,
                Threshold(tier.MinAmount),
                i < filled ? "filled" : i == filled ? "next" : "locked",
                i < filled ? FilledStatus(tier)
                    : i == filled ? SiteText.Pick("Prochaine ruche", "Next hive")
                    : SiteText.Pick("À peupler", "To fill"),
                i == filled ? step : 0)).ToArray();
            return new LoyaltyBee(step, filled, hives);
        }
    }

    private string FilledStatus(LoyaltyOffer tier) =>
        SingleOrder || !SignedIn ? SiteText.Pick("Peuplée", "Filled")
        : Received.Contains(tier.Id) ? SiteText.Pick("Déjà reçu", "Already received")
        : Upcoming ? SiteText.Pick("À recevoir", "Coming")
        : SiteText.Pick("Offert", "Free");

    // Sur le chemin, les montants ronds s'écrivent sans centimes pour tenir sous les ruches.
    private string Threshold(decimal amount) => SingleOrder
        ? SiteText.Pick($"Dès {amount:0.00} €", $"From {amount:0.00} €")
        : $"{amount.ToString(amount % 1 == 0 ? "0" : "0.00")} €";

    /// <summary>Résumé sous le chemin : les cadeaux gagnés, puis le prochain à atteindre.</summary>
    public LoyaltySummary Summary
    {
        get
        {
            // Sans compte, rien n'est encore joint : on montre les paliers atteints.
            var won = (SignedIn ? Gifts : Reached).Select(o => o.Name).ToArray();
            var next = Next;
            var repeatsAfterPayment = !SingleOrder && SignedIn && !Upcoming
                && Tiers.Count > 0 && Reached.Count == Tiers.Count && Gifts.Any(g => g.Id == Tiers[^1].Id);
            return new LoyaltySummary(
                Upcoming ? SiteText.Pick("À votre prochaine commande", "With your next order")
                    : SiteText.Pick("Débloqué", "Unlocked"),
                won,
                next?.Name,
                next is null ? null : $"{next.MinAmount - Amount:0.00} €",
                repeatsAfterPayment
                    ? SiteText.Pick("Après validation de cette commande, votre programme repartira de zéro.", "After this order is paid, your programme will restart at zero.")
                    : won.Length == 0 && next is null && Tiers.Count > 0
                    ? SiteText.Pick("Tous vos cadeaux ont été reçus.", "You’ve received all your gifts.")
                    : null);
        }
    }
}

public record LoyaltySummary(string WonTitle, IReadOnlyList<string> Won, string? NextName, string? NextAmount, string? Done);

/// <summary>Les deux types de cadeaux d'un même panier : sur la commande et sur l'ensemble des commandes.</summary>
public record LoyaltyOutcome(LoyaltyResult Order, LoyaltyResult Total, int Cycle = 0)
{
    public static readonly LoyaltyOutcome None = new(
        new LoyaltyResult(false, [], 0m, LoyaltyScope.SingleOrder), new LoyaltyResult(false, [], 0m));

    public IReadOnlyList<LoyaltyResult> Tracks => [Order, Total];
    /// <summary>Résultat visuel du rucher : tous les paliers, chacun mesuré avec son propre type de montant.</summary>
    public LoyaltyResult Rucher
    {
        get
        {
            var hives = Tracks.Select(track => track.Bee)
                .Where(bee => bee is not null)
                .SelectMany(bee => bee!.Hives)
                .ToArray();
            var filled = hives.Count(hive => hive.State == "filled");
            var bee = hives.Length == 0
                ? null
                : new LoyaltyBee(
                    filled == hives.Length
                        ? LoyaltyBee.Parts
                        : hives.Where(hive => hive.State == "next").Select(hive => hive.Step).DefaultIfEmpty(0).Max(),
                    filled,
                    hives);
            return Order with
            {
                DisplayKey = "all",
                Tiers = Tracks.SelectMany(track => track.Tiers).ToArray(),
                BeeOverride = bee
            };
        }
    }
    public IReadOnlyList<LoyaltyResult> Displays => [.. Tracks, Rucher];
    public IReadOnlyList<LoyaltyOffer> Gifts => Tracks.SelectMany(t => t.Gifts).ToArray();
}

public static class LoyaltyRules
{
    /// <param name="received">Cadeaux cumulés déjà reçus pendant ce cycle.</param>
    public static LoyaltyOutcome Evaluate(IEnumerable<LoyaltyOffer> offers, decimal cartAmount, int previousOrders,
        bool signedIn, decimal paidAmount = 0m, IReadOnlySet<int>? received = null, int cycle = 0)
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

        LoyaltyResult Track(LoyaltyScope scope, decimal amount)
        {
            var result = new LoyaltyResult(signedIn, Tiers(eligible, scope), amount, scope);
            if (scope == LoyaltyScope.AllOrders && received is not null) result = result with { Received = received };
            return signedIn
                ? result with { Gifts = result.Reached.Where(t => !result.Received.Contains(t.Id) && Reserve(t)).ToArray() }
                : result;
        }

        var order = Track(LoyaltyScope.SingleOrder, cartAmount);
        return new LoyaltyOutcome(order, Track(LoyaltyScope.AllOrders, paidAmount + cartAmount), cycle);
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

        var history = await HistoryAsync(userId);
        return LoyaltyRules.Evaluate(offers, amount, history.PreviousOrders, signedIn: true,
            history.PaidAmount, history.Received, history.Cycle);
    }

    /// <summary>Paliers cumulés d'un client connecté, hors panier. Nul si le programme n'a rien à lui montrer.</summary>
    public async Task<LoyaltyResult?> JourneyAsync(ClaimsPrincipal user)
    {
        var userId = SignedInId(user);
        if (userId is null || !(await _shop.GetAsync()).AccountsEnabled || !await IsSwitchedOnAsync()) return null;

        var offers = (await LoadGiftsAsync()).Where(g => g.IsActive).Select(g => ToOffer(g)).OfType<LoyaltyOffer>();
        var history = await HistoryAsync(userId);
        var total = LoyaltyRules.Evaluate(offers, 0m, history.PreviousOrders, signedIn: true,
            history.PaidAmount, history.Received, history.Cycle).Total;
        return total.Tiers.Count == 0 ? null : total with { Upcoming = true };
    }

    private static string? SignedInId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private sealed record LoyaltyHistory(int Cycle, int PreviousOrders, decimal PaidAmount, IReadOnlySet<int> Received);

    private async Task<LoyaltyHistory> HistoryAsync(string userId)
    {
        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId)
            .Select(o => new
            {
                o.Status,
                o.LoyaltyCycle,
                o.CompletesLoyaltyCycle,
                // Seules les lignes de produits portent une variante : animations et parrainages sont exclus.
                Products = o.Lines.Where(l => l.ProductVariantId != null && !l.IsLoyaltyGift)
                    .Select(l => new { l.UnitPrice, l.Quantity }).ToList(),
                Gifts = o.Lines.Where(l => l.LoyaltyGiftId != null)
                    .Select(l => l.LoyaltyGiftId!.Value).ToList()
            })
            .ToListAsync();

        var paidOrders = orders.Where(o => Accounting.PaidStatuses.Contains(o.Status)).ToList();
        var previousCompletedCycle = paidOrders.Where(o => o.CompletesLoyaltyCycle)
            .Select(o => o.LoyaltyCycle).DefaultIfEmpty(-1).Max();
        var cycle = previousCompletedCycle + 1;
        var activeCycleOrders = orders.Where(o => o.LoyaltyCycle == cycle
            && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded).ToList();

        // Somme en mémoire : SQLite n'additionne pas les montants enregistrés en texte.
        var paidAmount = activeCycleOrders.Where(o => Accounting.PaidStatuses.Contains(o.Status))
            .SelectMany(o => o.Products).Sum(line => line.UnitPrice * line.Quantity);
        // Une commande en attente réserve déjà ses cadeaux ; annulée ou remboursée, elle les libère.
        var received = activeCycleOrders.SelectMany(o => o.Gifts).ToHashSet();
        return new LoyaltyHistory(cycle, paidOrders.Count, paidAmount, received);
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
