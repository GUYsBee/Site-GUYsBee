using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shipping;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Commande;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly CartService _cart;
    private readonly ShopSettings _shop;
    private readonly IntegrationSettings _integrations;
    private readonly RelayPointService _relays;
    private readonly LoyaltyService _loyalty;
    private readonly GeoLocator _geo;
    private RelayConnections? _relayConnections;
    private Dictionary<int, int> _preparationDays = new();
    private int _parcelWeightGrams;
    private int _colissimoWeightGrams;
    private HashSet<int> _restrictedShippingMethodIds = [];

    public IndexModel(AppDbContext db, CartService cart, ShopSettings shop, IntegrationSettings integrations,
        RelayPointService relays, LoyaltyService loyalty, GeoLocator geo)
    {
        _db = db;
        _cart = cart;
        _shop = shop;
        _integrations = integrations;
        _relays = relays;
        _loyalty = loyalty;
        _geo = geo;
    }

    public ColissimoSettings Colissimo { get; private set; } = new();

    [BindProperty] public InputModel Input { get; set; } = new();

    public ShopConfig Config { get; private set; } = new(false, false, false, "");
    public List<CartItem> Items { get; private set; } = new();
    public IReadOnlyList<ShippingQuote> Quotes { get; private set; } = Array.Empty<ShippingQuote>();
    public Dictionary<int, ShippingKind> Kinds { get; private set; } = new();
    public IReadOnlyList<RelayPoint> RelayPoints { get; private set; } = [];
    public decimal ItemsTotal => Items.Sum(i => i.LineTotal);
    public LoyaltyOutcome Loyalty { get; private set; } = LoyaltyOutcome.None;
    public bool HasPhysicalItems => Items.Any(i => i.IsPhysical);
    public bool HasWorkshopItems => Items.Any(i => i.IsWorkshop);
    public bool HasSponsorshipItems => Items.Any(i => i.IsSponsorship);
    public bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    public class InputModel
    {
        [Required(ErrorMessage = "Merci d'indiquer votre e-mail."), EmailAddress(ErrorMessage = "E-mail invalide.")]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Merci d'indiquer votre prénom.")] public string FirstName { get; set; } = "";
        [Required(ErrorMessage = "Merci d'indiquer votre nom.")] public string LastName { get; set; } = "";
        public string? Phone { get; set; }
        public string AddressLine { get; set; } = "";
        [RegularExpression(@"^\d{5}$", ErrorMessage = "Indiquez un code postal français à cinq chiffres.")]
        public string PostalCode { get; set; } = "";
        public string City { get; set; } = "";
        public bool BillingSameAsDelivery { get; set; } = true;
        public string? BillingName { get; set; }
        public string? BillingAddressLine { get; set; }
        [RegularExpression(@"^\d{5}$", ErrorMessage = "Indiquez un code postal français à cinq chiffres.")]
        public string? BillingPostalCode { get; set; }
        public string? BillingCity { get; set; }
        public int? ShippingMethodId { get; set; }
        public string? RelayPointCode { get; set; }
        public int? RelayMethodId { get; set; }
        public string? Note { get; set; }
        public bool SaveToProfile { get; set; } = true;
        [Range(typeof(bool), "true", "true", ErrorMessage = "Merci d'accepter les conditions générales de vente.")]
        public bool AcceptCgv { get; set; }
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<IActionResult?> PrepareAsync()
    {
        Config = await _shop.GetAsync();
        if (!Config.Enabled) return NotFound();
        if (Config.AccountsEnabled && !IsSignedIn)
            return Redirect("/Compte/Connexion?returnUrl=%2FCommande");
        Items = await _cart.LoadAsync();
        if (Items.Count == 0) return RedirectToPage("/Panier");
        Loyalty = await _loyalty.EvaluateAsync(Items, User);
        return null;
    }

    private async Task LoadQuotesAsync()
    {
        if (!HasPhysicalItems)
        {
            Quotes = Array.Empty<ShippingQuote>();
            Kinds = new();
            return;
        }

        var methods = await _db.ShippingMethods.AsNoTracking()
            .Include(m => m.Zones).ThenInclude(z => z.Rates)
            .Where(m => m.IsActive).ToListAsync();
        methods.RemoveAll(method => method.Kind == ShippingKind.Relay);
        if (methods.Any(m => RelayOffer.All.ContainsKey(m.Kind)))
        {
            var connections = _relayConnections = await _integrations.GetRelayConnectionsAsync();
            methods.RemoveAll(m => RelayOffer.All.ContainsKey(m.Kind) && !_relays.IsAvailable(m.Kind, connections));
        }
        _restrictedShippingMethodIds = methods
            .Where(method => method.Zones.Any(zone => !string.IsNullOrWhiteSpace(zone.PostalPrefixes)))
            .Select(method => method.Id).ToHashSet();
        Kinds = methods.ToDictionary(m => m.Id, m => m.Kind);
        _preparationDays = methods.ToDictionary(m => m.Id, m => m.PreparationDays);
        var lines = Items.Select(i => new CartLine(i.WeightGrams, i.Quantity, i.UnitPrice)).ToList();
        Colissimo = await _integrations.GetColissimoAsync();
        var colissimoLines = lines.ToList();
        if (Colissimo.Enabled && Colissimo.ParcelTareGrams > 0) colissimoLines.Add(new CartLine(Colissimo.ParcelTareGrams, 1, 0m));
        // Les cadeaux pèsent dans le colis mais n'augmentent pas le tarif payé par le client.
        var giftGrams = Loyalty.Gifts.Sum(g => g.WeightGrams);
        _parcelWeightGrams = lines.Sum(l => l.WeightGrams * l.Quantity) + giftGrams;
        _colissimoWeightGrams = colissimoLines.Sum(l => l.WeightGrams * l.Quantity) + giftGrams;
        if (Colissimo.Enabled && Colissimo.MaxParcelGrams > 0 && _colissimoWeightGrams > Colissimo.MaxParcelGrams)
            methods.RemoveAll(m => m.Kind is ShippingKind.Parcel or ShippingKind.Relay or ShippingKind.ColissimoRelay or ShippingKind.ColissimoRelayDirect);
        Quotes = methods.OrderBy(m => m.SortOrder)
            .SelectMany(m => ShippingCalculator.Quote([m],
                m.Kind is not (ShippingKind.ColissimoRelay or ShippingKind.ColissimoRelayDirect)
                    && RelayOffer.All.ContainsKey(m.Kind) ? lines : colissimoLines,
                Input.PostalCode))
            .ToList();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (await PrepareAsync() is { } early) return early;

        if (IsSignedIn)
        {
            var uid = UserId;
            var profile = await _db.CustomerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == uid);
            Input.Email = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "";
            if (profile is not null)
            {
                Input.FirstName = profile.FirstName;
                Input.LastName = profile.LastName;
                Input.Phone = profile.Phone;
                Input.AddressLine = profile.AddressLine ?? "";
                Input.PostalCode = profile.PostalCode ?? "";
                Input.City = profile.City ?? "";
                Input.BillingSameAsDelivery = profile.BillingSameAsDelivery;
                Input.BillingName = profile.BillingName;
                Input.BillingAddressLine = profile.BillingAddressLine;
                Input.BillingPostalCode = profile.BillingPostalCode;
                Input.BillingCity = profile.BillingCity;
            }
        }
        ModelState.Clear();
        await LoadQuotesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRefreshAsync()
    {
        if (await PrepareAsync() is { } early) return early;
        ModelState.Clear();
        await LoadQuotesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSearchRelayAsync(int relayMethodId)
    {
        if (await PrepareAsync() is { } early) return early;
        ModelState.Clear();
        Input.ShippingMethodId = relayMethodId;
        Input.RelayPointCode = null;
        await LoadQuotesAsync();
        if (Quotes.Any(q => q.MethodId == relayMethodId) && RelayOffer.All.ContainsKey(Kinds[relayMethodId]))
            await LoadRelayPointsAsync(relayMethodId);
        else
            ModelState.AddModelError("Input.ShippingMethodId", "Ce mode de livraison en point relais n’est pas disponible.");
        return Page();
    }

    private async Task<bool> LoadRelayPointsAsync(int methodId)
    {
        var postalCode = Input.PostalCode?.Trim();
        if (postalCode is not { Length: 5 } || !postalCode.All(char.IsAsciiDigit))
        {
            ModelState.AddModelError("Input.PostalCode", "Indiquez un code postal français à cinq chiffres pour rechercher les points relais.");
            return false;
        }

        var kind = Kinds[methodId];
        var carrier = RelayOffer.All[kind].DirectCarrier;
        if (carrier is DirectRelayCarrier.Colissimo or DirectRelayCarrier.Chronopost && string.IsNullOrWhiteSpace(Input.City))
        {
            ModelState.AddModelError("Input.City", "Indiquez votre ville avant de rechercher les points relais.");
            return false;
        }
        var connections = _relayConnections ?? await _integrations.GetRelayConnectionsAsync();
        var search = new RelaySearch(postalCode, Input.City?.Trim(), Input.AddressLine?.Trim(),
            carrier == DirectRelayCarrier.Colissimo ? _colissimoWeightGrams : _parcelWeightGrams, _preparationDays[methodId]);
        var points = await _relays.SearchAsync(kind, connections, search, HttpContext.RequestAborted);
        if (points is null)
        {
            ModelState.AddModelError("Input.RelayPointCode", "La recherche de points relais est temporairement indisponible. Réessayez ou choisissez un autre mode de livraison.");
            return false;
        }
        RelayPoints = points;
        if (points.Count == 0)
            ModelState.AddModelError("Input.RelayPointCode", "Aucun point relais trouvé près de ce code postal pour ce mode de livraison.");
        return points.Count > 0;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (await PrepareAsync() is { } early) return early;
        await LoadQuotesAsync();

        var quote = Quotes.FirstOrDefault(q => q.MethodId == Input.ShippingMethodId);
        string? relayPointLabel = null;
        if (HasPhysicalItems && string.IsNullOrWhiteSpace(Input.AddressLine)) ModelState.AddModelError("Input.AddressLine", "Merci d'indiquer votre adresse.");
        if (HasPhysicalItems && string.IsNullOrWhiteSpace(Input.PostalCode)) ModelState.AddModelError("Input.PostalCode", "Merci d'indiquer le code postal.");
        if (HasPhysicalItems && string.IsNullOrWhiteSpace(Input.City)) ModelState.AddModelError("Input.City", "Merci d'indiquer la ville.");
        if (HasPhysicalItems && quote is null)
            ModelState.AddModelError("Input.ShippingMethodId", "Merci de choisir un mode de livraison.");
        else if (quote is not null && RelayOffer.All.ContainsKey(Kinds[quote.MethodId]))
        {
            if (Input.RelayMethodId != quote.MethodId)
                ModelState.AddModelError("Input.RelayPointCode", "Recherchez puis choisissez un point relais pour ce mode de livraison.");
            else if (await LoadRelayPointsAsync(quote.MethodId))
            {
                var point = RelayPoints.FirstOrDefault(p => p.Code == Input.RelayPointCode);
                if (string.IsNullOrWhiteSpace(Input.RelayPointCode))
                    ModelState.AddModelError("Input.RelayPointCode", "Choisissez un point relais dans la liste.");
                else if (point is null)
                    ModelState.AddModelError("Input.RelayPointCode", "Le point relais choisi n’est plus proposé. Sélectionnez un autre point.");
                else
                    relayPointLabel = $"{point.Name} - {point.Address} (réf. {point.Code})";
            }
        }
        if (quote is not null && _restrictedShippingMethodIds.Contains(quote.MethodId)
            && !string.IsNullOrWhiteSpace(Input.AddressLine)
            && Input.PostalCode is { Length: 5 }
            && Input.PostalCode.All(char.IsAsciiDigit)
            && !string.IsNullOrWhiteSpace(Input.City))
            await ValidateRestrictedDeliveryAddressAsync();
        if (!Input.BillingSameAsDelivery
            && (string.IsNullOrWhiteSpace(Input.BillingName) || string.IsNullOrWhiteSpace(Input.BillingAddressLine)
                || string.IsNullOrWhiteSpace(Input.BillingPostalCode) || string.IsNullOrWhiteSpace(Input.BillingCity)))
            ModelState.AddModelError("Input.BillingName", "Merci de compléter l'adresse de facturation.");
        if (!ModelState.IsValid) return Page();

        var ids = Items.Where(i => i.IsPhysical).Select(i => i.VariantId).ToList();
        var variants = await _db.ProductVariants.Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id);
        var sponsorshipIds = Items.Where(i => i.IsSponsorship).Select(i => i.SponsorshipPlanId!.Value).ToList();
        var sponsorshipPlans = await _db.SponsorshipPlans
            .Where(p => sponsorshipIds.Contains(p.Id) && p.IsVisible && p.IsOnlineEnabled)
            .ToDictionaryAsync(p => p.Id);
        var order = new Order
        {
            Number = await NewNumberAsync(),
            Status = OrderStatus.Pending,
            UserId = IsSignedIn ? UserId : null,
            CustomerName = $"{Input.FirstName.Trim()} {Input.LastName.Trim()}",
            CustomerEmail = Input.Email.Trim(),
            CustomerPhone = Input.Phone?.Trim(),
            AddressLine = Input.AddressLine.Trim(),
            PostalCode = Input.PostalCode.Trim(),
            City = Input.City.Trim(),
            BillingName = Input.BillingSameAsDelivery ? $"{Input.FirstName.Trim()} {Input.LastName.Trim()}" : Input.BillingName!.Trim(),
            BillingAddressLine = Input.BillingSameAsDelivery ? Input.AddressLine.Trim() : Input.BillingAddressLine!.Trim(),
            BillingPostalCode = Input.BillingSameAsDelivery ? Input.PostalCode.Trim() : Input.BillingPostalCode!.Trim(),
            BillingCity = Input.BillingSameAsDelivery ? Input.City.Trim() : Input.BillingCity!.Trim(),
            ShippingMethodId = quote?.MethodId,
            ShippingMethodLabel = quote?.MethodName ?? "Sans livraison",
            RelayPointLabel = relayPointLabel,
            CustomerNote = Input.Note?.Trim(),
            ItemsTotal = ItemsTotal,
            ShippingCost = quote?.Price ?? 0m,
            Total = ItemsTotal + (quote?.Price ?? 0m),
            LoyaltyCycle = IsSignedIn ? Loyalty.Cycle : 0,
        };
        foreach (var i in Items)
        {
            var line = new OrderLine
            {
                ProductVariantId = i.IsPhysical ? i.VariantId : null,
                WorkshopSessionId = i.WorkshopSessionId,
                SponsorshipPlanId = i.SponsorshipPlanId,
                Label = i.Label,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                WeightGrams = i.WeightGrams,
            };

            if (i.IsWorkshop)
            {
                var session = await _db.WorkshopSessions.Include(s => s.Bookings)
                    .FirstOrDefaultAsync(s => s.Id == i.WorkshopSessionId && s.IsVisible && s.StartsAt > DateTime.Now);
                if (session is null)
                {
                    ModelState.AddModelError("", "Un créneau n’est plus disponible : merci de vérifier votre panier.");
                    return Page();
                }
                var occupied = session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
                if (occupied + i.Quantity > session.Capacity)
                {
                    ModelState.AddModelError("", $"Il ne reste plus assez de places pour « {i.Label} ».");
                    return Page();
                }
                order.Lines.Add(line);
                _db.WorkshopBookings.Add(new WorkshopBooking
                {
                    WorkshopSessionId = session.Id,
                    Order = order,
                    OrderLine = line,
                    CustomerName = $"{Input.FirstName.Trim()} {Input.LastName.Trim()}",
                    CustomerEmail = Input.Email.Trim(),
                    CustomerPhone = Input.Phone?.Trim(),
                    Quantity = i.Quantity,
                    Status = WorkshopBookingStatus.Pending
                });
                continue;
            }

            if (i.IsSponsorship)
            {
                if (!sponsorshipPlans.TryGetValue(i.SponsorshipPlanId!.Value, out var plan))
                {
                    ModelState.AddModelError("", "Une formule de parrainage n’est plus disponible : merci de vérifier votre panier.");
                    return Page();
                }
                var expectedPrice = plan.TwelveMonthPrice;
                if (expectedPrice != i.UnitPrice)
                {
                    ModelState.AddModelError("", "Le tarif d’une formule de parrainage a changé : merci de vérifier votre panier.");
                    return Page();
                }
                order.Lines.Add(line);
                continue;
            }

            if (!variants.TryGetValue(i.VariantId, out var v) || v.Stock < i.Quantity)
            {
                ModelState.AddModelError("", "Le stock a changé : merci de vérifier votre panier.");
                return Page();
            }
            v.Stock -= i.Quantity;
            order.Lines.Add(line);
        }
        foreach (var gift in Loyalty.Gifts) await AddGiftAsync(order, gift);
        var finalCumulativeGiftId = Loyalty.Total.Tiers.LastOrDefault()?.Id;
        order.CompletesLoyaltyCycle = finalCumulativeGiftId is { } finalGiftId
            && order.Lines.Any(line => line.LoyaltyGiftId == finalGiftId);
        _db.Orders.Add(order);

        if (HasPhysicalItems && IsSignedIn && Input.SaveToProfile) await SaveProfileAsync();
        await _db.SaveChangesAsync();

        _cart.Clear();
        TempData["OrderNumber"] = order.Number;
        return Redirect($"/Commande/Confirmation/{order.Number}");
    }

    private async Task ValidateRestrictedDeliveryAddressAsync()
    {
        var validation = await _geo.ValidateFrenchAddressAsync(
            Input.AddressLine, Input.PostalCode, Input.City, HttpContext.RequestAborted);
        if (validation.Status == FrenchAddressValidationStatus.Valid)
        {
            Input.PostalCode = validation.PostalCode!;
            Input.City = validation.City!;
            return;
        }

        ModelState.AddModelError(
            "Input.AddressLine",
            validation.Status == FrenchAddressValidationStatus.Unavailable
                ? "Nous ne pouvons pas vérifier cette adresse pour la zone de livraison. Réessayez dans quelques instants."
                : "Cette adresse ne correspond pas au code postal et à la ville indiqués.");
    }

    private async Task AddGiftAsync(Order order, LoyaltyOffer gift)
    {
        if (gift.VariantId is { } variantId)
        {
            var variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.Id == variantId);
            if (variant is not { Stock: > 0 }) return;
            variant.Stock--;
        }
        order.Lines.Add(new OrderLine
        {
            ProductVariantId = gift.VariantId,
            Label = gift.Scope == LoyaltyScope.SingleOrder
                ? SiteText.Pick($"Cadeau fidélité (sur la commande) : {gift.Name}", $"Loyalty gift (this order): {gift.Name}")
                : SiteText.Pick($"Cadeau fidélité (achats cumulés) : {gift.Name}", $"Loyalty gift (all orders): {gift.Name}"),
            UnitPrice = 0m,
            Quantity = 1,
            WeightGrams = gift.WeightGrams,
            IsLoyaltyGift = true,
            LoyaltyGiftId = gift.Id,
        });
    }

    private async Task SaveProfileAsync()
    {
        var uid = UserId!;
        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == uid);
        if (profile is null)
        {
            profile = new CustomerProfile { UserId = uid };
            _db.CustomerProfiles.Add(profile);
        }
        profile.FirstName = Input.FirstName.Trim();
        profile.LastName = Input.LastName.Trim();
        profile.Phone = Input.Phone?.Trim();
        profile.AddressLine = Input.AddressLine.Trim();
        profile.PostalCode = Input.PostalCode.Trim();
        profile.City = Input.City.Trim();
        profile.BillingSameAsDelivery = Input.BillingSameAsDelivery;
        profile.BillingName = Input.BillingSameAsDelivery ? null : Input.BillingName?.Trim();
        profile.BillingAddressLine = Input.BillingSameAsDelivery ? null : Input.BillingAddressLine?.Trim();
        profile.BillingPostalCode = Input.BillingSameAsDelivery ? null : Input.BillingPostalCode?.Trim();
        profile.BillingCity = Input.BillingSameAsDelivery ? null : Input.BillingCity?.Trim();
        profile.UpdatedUtc = DateTime.UtcNow;
    }

    private async Task<string> NewNumberAsync()
    {
        while (true)
        {
            var number = $"GB-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 10000)}";
            if (!await _db.Orders.AnyAsync(o => o.Number == number)) return number;
        }
    }
}
