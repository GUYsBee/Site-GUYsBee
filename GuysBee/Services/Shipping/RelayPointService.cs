using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GuysBee.Data.Entities;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.WebUtilities;

namespace GuysBee.Services.Shipping;

public enum DirectRelayCarrier { MondialRelay, Chronopost, Colissimo }

public sealed record RelayOffer(string Name, string? BoxtalCode = null, DirectRelayCarrier? DirectCarrier = null)
{
    public static IReadOnlyDictionary<ShippingKind, RelayOffer> All { get; } =
        new Dictionary<ShippingKind, RelayOffer>
        {
            [ShippingKind.MondialRelay] = new("Mondial Relay", "MONR-CpourToi"),
            [ShippingKind.ChronopostRelay] = new("Chronopost Relais 13", "CHRP-ChronoRelais"),
            [ShippingKind.ColissimoRelay] = new("Colissimo Point Retrait (Boxtal)", "POFR-ColissimoPickupStation"),
            [ShippingKind.Shop2Shop] = new("Chronopost Shop2Shop", "CHRP-ChronoShoptoShop"),
            [ShippingKind.RelaisColis] = new("Relais Colis"),
            [ShippingKind.MondialRelayDirect] = new("Mondial Relay (contrat direct)", DirectCarrier: DirectRelayCarrier.MondialRelay),
            [ShippingKind.ChronopostRelayDirect] = new("Chronopost Relais 13 (contrat direct)", DirectCarrier: DirectRelayCarrier.Chronopost),
            [ShippingKind.Shop2ShopDirect] = new("Chronopost Shop2Shop (contrat direct)", DirectCarrier: DirectRelayCarrier.Chronopost),
            [ShippingKind.ColissimoRelayDirect] = new("Colissimo Point Retrait (contrat direct)", DirectCarrier: DirectRelayCarrier.Colissimo)
        };
}

public sealed record RelayPoint(string Code, string Name, string Address);
public sealed record RelaySearch(string PostalCode, string? City = null, string? Address = null, int WeightGrams = 0, int PreparationDays = 0);

public sealed class RelayPointService(IHttpClientFactory http, IWebHostEnvironment environment, DirectRelayClient direct,
    ILogger<RelayPointService> logger)
{
    public bool BoxtalAvailable(BoxtalConnection connection) =>
        connection.Configured && (!connection.UseSandbox || environment.IsDevelopment());

    public bool IsAvailable(ShippingKind kind, RelayConnections connections) =>
        RelayOffer.All.TryGetValue(kind, out var offer) && (offer.DirectCarrier is { } carrier
            ? connections.Direct.TryGetValue(kind, out var connection) && connection.IsConfigured(carrier)
            : offer.BoxtalCode is null ? connections.RelaisColis.Configured : BoxtalAvailable(connections.Boxtal));

    // An empty list means no points were found; null means the provider did not complete the search.
    public async Task<IReadOnlyList<RelayPoint>?> SearchAsync(
        ShippingKind kind, RelayConnections connections, RelaySearch search, CancellationToken cancellationToken, bool adminTest = false)
    {
        var offer = RelayOffer.All[kind];
        if (!IsAvailable(kind, connections) && !(adminTest && offer.BoxtalCode is not null && connections.Boxtal.Configured))
        {
            logger.LogWarning("Accès non configuré pour {Offer}.", offer.Name);
            return null;
        }
        try
        {
            return offer.DirectCarrier is { } carrier
                ? await direct.SearchAsync(carrier, connections.Direct[kind], search, cancellationToken)
                : offer.BoxtalCode is { } code
                    ? await SearchBoxtalAsync(code, connections.Boxtal, search.PostalCode, cancellationToken)
                    : await SearchRelaisColisAsync(connections.RelaisColis, search.PostalCode, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or System.Xml.XmlException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("Recherche de point relais indisponible pour {Offer} ({ErrorType}, HTTP {StatusCode}).",
                offer.Name, ex.GetType().Name, (ex as HttpRequestException)?.StatusCode);
            return null;
        }
    }

    private async Task<IReadOnlyList<RelayPoint>> SearchBoxtalAsync(string offerCode, BoxtalConnection connection,
        string postalCode, CancellationToken cancellationToken)
    {
        var baseUrl = connection.UseSandbox ? "https://api.boxtal.build" : "https://api.boxtal.com";
        var client = http.CreateClient("integrations");
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/iam/account-app/token");
        tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{connection.AccessKey}:{connection.SecretKey}")));
        using var tokenResponse = await client.SendAsync(tokenRequest, cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (string.IsNullOrWhiteSpace(token?.AccessToken))
            throw new JsonException("Boxtal n'a pas fourni de jeton.");

        var url = QueryHelpers.AddQueryString($"{baseUrl}/shipping/v3.2/parcel-point-by-shipping-offer",
            new Dictionary<string, string?>
            {
                ["countryIsoCode"] = "FR",
                ["postalCode"] = postalCode,
                ["operationType"] = "ARRIVAL",
                ["shippingOfferCode"] = offerCode
            });
        using var searchRequest = new HttpRequestMessage(HttpMethod.Get, url);
        searchRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        using var searchResponse = await client.SendAsync(searchRequest, cancellationToken);
        searchResponse.EnsureSuccessStatusCode();
        var result = await searchResponse.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken);
        if (result?.Content is null) throw new JsonException("Boxtal n'a pas fourni de liste de points relais.");

        var points = new List<RelayPoint>();
        foreach (var item in result.Content)
        {
            var point = item?.ParcelPoint;
            var location = point?.Location;
            if (string.IsNullOrWhiteSpace(point?.Code) || string.IsNullOrWhiteSpace(point.Name)
                || string.IsNullOrWhiteSpace(location?.Street) || string.IsNullOrWhiteSpace(location.PostalCode)
                || string.IsNullOrWhiteSpace(location.City))
            {
                logger.LogWarning("Point relais incomplet ignoré pour l'offre Boxtal {Offer}.", offerCode);
                continue;
            }

            var street = $"{location.Number} {location.Street}".Trim();
            points.Add(new(point.Code, point.Name, $"{street}, {location.PostalCode} {location.City}"));
        }
        return points.DistinctBy(p => p.Code).ToList();
    }

    private async Task<IReadOnlyList<RelayPoint>> SearchRelaisColisAsync(RelaisColisConnection connection,
        string postalCode, CancellationToken cancellationToken)
    {
        var geoUrl = $"https://geo.api.gouv.fr/communes?codePostal={postalCode}&fields=centre&limit=1";
        var communes = await http.CreateClient("geo").GetFromJsonAsync<List<Commune>>(geoUrl, cancellationToken);
        if (communes is { Count: 0 }) return [];
        if (communes?.FirstOrDefault()?.Centre?.Coordinates is not { Length: 2 } coordinates)
            throw new JsonException("Le centre de la commune n'a pas été fourni.");

        var url = QueryHelpers.AddQueryString(
            "https://service.relaiscolis.com/wslisterelaisproches/RelaisProches/Liste", "key", connection.MappingKey!);
        using var response = await http.CreateClient("relais-colis").PostAsJsonAsync(url, new
        {
            Lon = coordinates[0],
            Lat = coordinates[1],
            EnsCode = connection.StoreCode,
            RelaisMax = "0",
            RelaisSmart = "",
            RelaisActifouTF = "1",
            RelaisCodeCountry = "FRA",
            RayonRecherche = 100000,
            Delailogistique = 5,
            AdresseSaisie = postalCode,
            NbRelais = 30,
            Activity = ""
        }, RelaisColisJsonOptions, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<RelaisColisResponse>(cancellationToken);
        if (result?.PoisList is null || result.ErrorsList is not { Length: 0 })
            throw new JsonException("Relais Colis n'a pas fourni de liste exploitable.");

        var points = new List<RelayPoint>();
        foreach (var point in result.PoisList)
        {
            if (point?.AffichageLien != "OK") continue;
            if (string.IsNullOrWhiteSpace(point.RelaisId) || string.IsNullOrWhiteSpace(point.Nomdepositaire)
                || string.IsNullOrWhiteSpace(point.Geocoadresse) || string.IsNullOrWhiteSpace(point.Postalcode)
                || string.IsNullOrWhiteSpace(point.Commune))
            {
                logger.LogWarning("Point relais incomplet ignoré pour Relais Colis.");
                continue;
            }
            points.Add(new(point.RelaisId, point.Nomdepositaire, $"{point.Geocoadresse}, {point.Postalcode} {point.Commune}"));
        }
        return points.DistinctBy(p => p.Code).ToList();
    }

    private static readonly JsonSerializerOptions RelaisColisJsonOptions = new();
    private sealed record Commune(Centre? Centre);
    private sealed record Centre(double[]? Coordinates);
    private sealed record RelaisColisResponse(List<RelaisColisPoint?>? PoisList, JsonElement[]? ErrorsList);
    private sealed record RelaisColisPoint(string? RelaisId, string? Nomdepositaire, string? Geocoadresse,
        string? Postalcode, string? Commune, string? AffichageLien);
    private sealed record TokenResponse(string? AccessToken);
    private sealed record SearchResponse(List<NearbyPoint?>? Content);
    private sealed record NearbyPoint(ParcelPoint? ParcelPoint);
    private sealed record ParcelPoint(string? Code, string? Name, Location? Location);
    private sealed record Location(string? Number, string? Street, string? PostalCode, string? City);
}
