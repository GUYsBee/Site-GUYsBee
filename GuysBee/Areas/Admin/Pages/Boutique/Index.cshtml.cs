using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shipping;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Boutique;

public sealed record DeliveryPreview(IReadOnlyList<string> Errors, IReadOnlyList<ShippingQuote> Quotes, IReadOnlyList<string> Unavailable);

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly RelayPointService _relays;
    private readonly IntegrationSettings _integrations;
    public IndexModel(AppDbContext db, RelayPointService relays, IntegrationSettings integrations)
        => (_db, _relays, _integrations) = (db, relays, integrations);

    [BindProperty] public bool ShopEnabled { get; set; }
[BindProperty] public bool AccountsEnabled { get; set; }
    [BindProperty] public bool HistoryEnabled { get; set; }
    [BindProperty] public List<MethodInput> Methods { get; set; } = new();
    // Saisies reçues en texte : « 4,50 » et « 4.50 » sont acceptés quelle que soit la langue affichée.
    [BindProperty] public Dictionary<int, string?> ZonePrices { get; set; } = new();
    [BindProperty] public Dictionary<int, string?> RatePrices { get; set; } = new();

    public List<ShippingMethod> ShippingMethods { get; private set; } = new();
    public bool BoxtalAvailable { get; private set; }
    public bool RelaisColisAvailable { get; private set; }
    public int? OpenMethodId { get; private set; }
    public IEnumerable<KeyValuePair<ShippingKind, RelayOffer>> AvailableRelayOffers =>
        RelayOffer.All.Where(offer => ShippingMethods.All(m => m.Kind != offer.Key));

    /// <summary>Identifiants des champs dont la saisie n'a pas pu être lue.</summary>
    public HashSet<string> Invalid { get; } = new();

    public class MethodInput
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool IsActive { get; set; }
        public string? CustomerMessage { get; set; }
        public string? FreeAboveAmount { get; set; }
        public string? PreparationDays { get; set; }
        public string? DeliveryMinDays { get; set; }
        public string? DeliveryMaxDays { get; set; }
    }

    public static string KindLabel(ShippingKind kind) => RelayOffer.All.TryGetValue(kind, out var offer) ? offer.Name : kind switch
    {
        ShippingKind.Pickup => SiteText.Pick("Retrait sur place", "Collection in person"),
        ShippingKind.Parcel => SiteText.Pick("Colissimo à domicile", "Colissimo home delivery"),
        ShippingKind.Relay => SiteText.Pick("Ancien point relais (indisponible)", "Legacy collection point (unavailable)"),
        _ => SiteText.Pick("Tournée locale", "Local delivery"),
    };

    /// <summary>Résumé en une ligne des tarifs enregistrés d'un mode de livraison.</summary>
    public static string PriceSummary(ShippingMethod method)
    {
        var prices = method.Zones
            .SelectMany(z => z.Rates.Count > 0 ? z.Rates.Select(r => (decimal?)r.Price) : new[] { z.FlatPrice })
            .OfType<decimal>()
            .ToList();
        if (method.Kind == ShippingKind.Pickup && method.Zones.Count == 0) prices.Add(0m);

        if (prices.Count == 0) return SiteText.Pick("Aucun tarif indiqué", "No price set");
        var min = prices.Min();
        var max = prices.Max();
        if (max == 0) return SiteText.Pick("Gratuit", "Free");

        var text = min == max
            ? Euro(min, "0.00")
            : SiteText.Pick($"de {Euro(min, "0.00")} à {Euro(max, "0.00")}", $"from {Euro(min, "0.00")} to {Euro(max, "0.00")}");
        if (method.FreeAboveAmount is { } free)
        {
            var threshold = Euro(free, free == decimal.Truncate(free) ? "0" : "0.00");
            text += SiteText.Pick($", offerte dès {threshold}", $", free from {threshold}");
        }
        return text;
    }

    private static string Euro(decimal value, string format) =>
        SiteText.Pick($"{value.ToString(format)} €", $"€{value.ToString(format)}");

    private Task<List<ShippingMethod>> LoadMethodsAsync() =>
        _db.ShippingMethods.AsNoTracking().Include(m => m.Zones).ThenInclude(z => z.Rates)
            .OrderBy(m => m.SortOrder).ToListAsync();

    public async Task OnGetAsync(int? mode)
    {
        OpenMethodId = mode;
        var s = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        ShopEnabled = ShopKeys.IsOn(s, ShopKeys.Enabled);
        AccountsEnabled = ShopKeys.IsOn(s, ShopKeys.AccountsEnabled);
        HistoryEnabled = ShopKeys.IsOn(s, ShopKeys.HistoryEnabled);
        ShippingMethods = await LoadMethodsAsync();
        await LoadConnectionsAsync();
    }

    private async Task<RelayConnections> LoadConnectionsAsync()
    {
        var connections = await _integrations.GetRelayConnectionsAsync();
        BoxtalAvailable = _relays.BoxtalAvailable(connections.Boxtal);
        RelaisColisAvailable = connections.RelaisColis.Configured;
        return connections;
    }

    public async Task<IActionResult> OnPostAddRelayAsync(ShippingKind? kind)
    {
        if (kind is not { } value || !RelayOffer.All.TryGetValue(value, out var offer))
        {
            TempData["Error"] = SiteText.Pick("Choisissez une offre de livraison en point relais.", "Choose a collection point delivery offer.");
            return RedirectToPage();
        }
        if (await _db.ShippingMethods.AnyAsync(m => m.Kind == value))
        {
            TempData["Error"] = SiteText.Pick("Ce mode de livraison existe déjà.", "This delivery method already exists.");
            return RedirectToPage();
        }

        var method = new ShippingMethod
        {
            Kind = value,
            Name = offer.Name,
            IsActive = false,
            SortOrder = 10 + (int)value,
            Zones = [new ShippingZone { Name = "France" }]
        };
        _db.ShippingMethods.Add(method);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Mode ajouté. Renseignez son tarif avant de l’activer.", "Method added. Set its price before enabling it.");
        return RedirectToPage(null, null, new { mode = method.Id }, $"gb-delivery-{method.Id}");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var connections = await LoadConnectionsAsync();
        var methods = await _db.ShippingMethods.Include(m => m.Zones).ThenInclude(z => z.Rates).ToListAsync();
        var errors = Apply(methods, connections);

        if (errors.Count > 0)
        {
            ShippingMethods = await LoadMethodsAsync();
            TempData["Error"] = SiteText.Pick(
                $"Rien n'a été enregistré. Merci de vérifier : {string.Join(", ", errors)}. Écrivez les prix comme 4,50 et les jours en chiffres.",
                $"Nothing was saved. Please check: {string.Join(", ", errors)}. Enter prices like 4.50 and days as whole numbers.");
            return Page();
        }

        await SetAsync(ShopKeys.Enabled, ShopEnabled ? "1" : "0");
        await SetAsync(ShopKeys.AccountsEnabled, AccountsEnabled ? "1" : "0");
        await SetAsync(ShopKeys.HistoryEnabled, HistoryEnabled ? "1" : "0");
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Paramètres de la boutique enregistrés.", "Shop settings saved.");
        return RedirectToPage();
    }

    /// <summary>Ce que paierait un client avec les réglages à l'écran, sans rien enregistrer.</summary>
    public async Task<IActionResult> OnPostPreviewAsync(string? testAmount, string? testWeight, string? testPostalCode)
    {
        var connections = await LoadConnectionsAsync();
        var methods = await LoadMethodsAsync();
        var errors = Apply(methods, connections);

        if (!AdminInput.TryPrice(testAmount, out var amount))
            errors.Add(SiteText.Pick("montant du panier test", "test basket amount"));
        if (!AdminInput.TryPrice(testWeight, out var kilos) || kilos > 1000)
            errors.Add(SiteText.Pick("poids du colis test", "test parcel weight"));
        if (errors.Count > 0)
            return Partial("_DeliveryPreview", new DeliveryPreview(errors, [], []));

        var cart = new[] { new CartLine((int)Math.Round(kilos * 1000), 1, amount) };
        var postalCode = testPostalCode?.Trim();
        var quotes = ShippingCalculator.Quote(methods, cart, postalCode);
        var unavailable = methods.Where(m => m.IsActive && quotes.All(q => q.MethodId != m.Id))
            .OrderBy(m => m.SortOrder).Select(m => m.Name).ToList();
        return Partial("_DeliveryPreview", new DeliveryPreview([], quotes, unavailable));
    }

    /// <summary>Reporte la saisie sur les modes de livraison et liste les champs illisibles.</summary>
    private List<string> Apply(List<ShippingMethod> methods, RelayConnections connections)
    {
        var errors = new List<string>();
        foreach (var input in Methods)
        {
            var m = methods.FirstOrDefault(x => x.Id == input.Id);
            if (m is null) continue;
            var label = KindLabel(m.Kind);
            void Reject(string inputId, string field)
            {
                Invalid.Add(inputId);
                errors.Add($"{label} ({field})");
            }

            if (!string.IsNullOrWhiteSpace(input.Name)) m.Name = input.Name.Trim();
            var wasActive = m.IsActive;
            m.IsActive = m.Kind != ShippingKind.Relay && input.IsActive;
            m.CustomerMessage = input.CustomerMessage?.Trim();

            if (string.IsNullOrWhiteSpace(input.FreeAboveAmount)) m.FreeAboveAmount = null;
            else if (AdminInput.TryPrice(input.FreeAboveAmount, out var free)) m.FreeAboveAmount = free > 0 ? free : null;
            else Reject($"m-free-{m.Id}", SiteText.Pick("livraison offerte à partir de", "free delivery from"));

            if (AdminInput.TryCount(input.PreparationDays, out var days)) m.PreparationDays = days;
            else Reject($"m-prep-{m.Id}", SiteText.Pick("jours de préparation", "preparation days"));

            var hasRelaySearch = RelayOffer.All.ContainsKey(m.Kind);
            if (hasRelaySearch)
            {
                if (string.IsNullOrWhiteSpace(input.DeliveryMinDays) && string.IsNullOrWhiteSpace(input.DeliveryMaxDays))
                    m.DeliveryMinDays = m.DeliveryMaxDays = null;
                else if (AdminInput.TryCount(input.DeliveryMinDays, out var min)
                    && AdminInput.TryCount(input.DeliveryMaxDays, out var max) && min <= max)
                    (m.DeliveryMinDays, m.DeliveryMaxDays) = (min, max);
                else Reject($"m-days-{m.Id}", SiteText.Pick("délais minimum et maximum", "minimum and maximum delivery times"));

                if (m.IsActive && !wasActive && !_relays.IsAvailable(m.Kind, connections))
                    Reject($"m-active-{m.Id}", SiteText.Pick("connexion au transporteur à configurer", "carrier connection must be configured"));
            }

            foreach (var z in m.Zones)
            {
                // Un tarif jamais renseigné peut rester vide ; un tarif existant ne peut pas être effacé.
                if (z.Rates.Count == 0 && ZonePrices.TryGetValue(z.Id, out var zoneText)
                    && (z.FlatPrice is not null || !string.IsNullOrWhiteSpace(zoneText)))
                {
                    if (AdminInput.TryPrice(zoneText, out var zonePrice)) z.FlatPrice = zonePrice;
                    else Reject($"z-{z.Id}", SiteText.Pick($"tarif {z.Name}", $"{z.Name} price"));
                }
                if (hasRelaySearch && m.IsActive && !m.Zones.Any(z => z.FlatPrice is not null || z.Rates.Count > 0))
                    Reject($"m-active-{m.Id}", SiteText.Pick("prix de la livraison manquant", "missing delivery price"));
                foreach (var r in z.Rates)
                {
                    if (!RatePrices.TryGetValue(r.Id, out var rateText)) continue;
                    if (AdminInput.TryPrice(rateText, out var ratePrice)) r.Price = ratePrice;
                    else Reject($"r-{r.Id}", SiteText.Pick($"tarif de {r.MinGrams} à {r.MaxGrams} g", $"price from {r.MinGrams} to {r.MaxGrams} g"));
                }
            }
        }

        return errors;
    }

    private async Task SetAsync(string key, string value)
    {
        var setting = await _db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting is null) _db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        else setting.Value = value;
    }
}
