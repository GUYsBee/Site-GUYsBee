using System.Globalization;
using System.Text;
using System.Text.Json;
using GuysBee.Data;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public enum FrenchAddressValidationStatus { Valid, Invalid, Unavailable }

public sealed record FrenchAddressValidation(
    FrenchAddressValidationStatus Status,
    string? PostalCode = null,
    string? City = null);

/// <summary>
/// Place les points de vente sur la carte : coordonnées lues dans le lien Google Maps,
/// sinon recherche de l'adresse sur OpenStreetMap (Nominatim).
/// </summary>
public class GeoLocator
{
    private readonly IHttpClientFactory _http;
    private readonly ILogger<GeoLocator> _logger;

    public GeoLocator(IHttpClientFactory http, ILogger<GeoLocator> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<(double Lat, double Lng)?> LocateAsync(string? mapUrl, string? address, CancellationToken ct = default)
    {
        if (MapLinks.Coordinates(mapUrl) is { } fromLink) return fromLink;
        if (string.IsNullOrWhiteSpace(address)) return null;
        try
        {
            var client = _http.CreateClient("geo");
            var url = "https://nominatim.openstreetmap.org/search?format=json&limit=1&countrycodes=fr&q=" + Uri.EscapeDataString(address.Trim());
            using var doc = JsonDocument.Parse(await client.GetStringAsync(url, ct));
            if (doc.RootElement.GetArrayLength() == 0) return null;
            var first = doc.RootElement[0];
            return (double.Parse(first.GetProperty("lat").GetString()!, CultureInfo.InvariantCulture),
                    double.Parse(first.GetProperty("lon").GetString()!, CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Adresse introuvable sur la carte : {Address}", address);
            return null;
        }
    }

    public async Task<FrenchAddressValidation> ValidateFrenchAddressAsync(
        string address, string postalCode, string city, CancellationToken ct = default)
    {
        address = address.Trim();
        postalCode = postalCode.Trim();
        city = city.Trim();
        if (address.Length == 0 || postalCode is not { Length: 5 } || !postalCode.All(char.IsAsciiDigit)
            || city.Length == 0)
            return new(FrenchAddressValidationStatus.Invalid);

        var query = Uri.EscapeDataString($"{address}, {city}");
        var url = $"https://api-adresse.data.gouv.fr/search/?q={query}&postcode={postalCode}&limit=5";
        try
        {
            var client = _http.CreateClient("geo");
            await using var stream = await client.GetStreamAsync(url, ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("features", out var features)
                || features.ValueKind != JsonValueKind.Array)
                return new(FrenchAddressValidationStatus.Unavailable);

            foreach (var feature in features.EnumerateArray())
            {
                if (!feature.TryGetProperty("properties", out var properties)
                    || !properties.TryGetProperty("postcode", out var foundPostal)
                    || !properties.TryGetProperty("city", out var foundCity)
                    || !properties.TryGetProperty("score", out var scoreElement)
                    || !scoreElement.TryGetDouble(out var score)
                    || score < 0.6
                    || !string.Equals(foundPostal.GetString(), postalCode, StringComparison.Ordinal)
                    || NormalizePlace(foundCity.GetString()) != NormalizePlace(city))
                    continue;

                return new(FrenchAddressValidationStatus.Valid, foundPostal.GetString(), foundCity.GetString());
            }
            return new(FrenchAddressValidationStatus.Invalid);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
                                   || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "Vérification d'adresse française temporairement indisponible.");
            return new(FrenchAddressValidationStatus.Unavailable);
        }
    }

    private static string NormalizePlace(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var result = new StringBuilder(value.Length);
        foreach (var character in value.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark
                && char.IsLetterOrDigit(character))
                result.Append(char.ToUpperInvariant(character));
        return result.ToString();
    }

    /// <summary>Complète les coordonnées manquantes (quelques-unes à la fois, pour respecter le service gratuit).</summary>
    public async Task FillMissingAsync(AppDbContext db, int max = 5, CancellationToken ct = default)
    {
        var done = 0;
        foreach (var sp in await db.SalePoints.Where(s => s.Latitude == null).Take(max).ToListAsync(ct))
        {
            if (await LocateAsync(sp.MapUrl, $"{sp.Address}, {sp.PostalCode} {sp.City}", ct) is { } c) { sp.Latitude = c.Lat; sp.Longitude = c.Lng; }
            if (++done >= max) break;
            await Task.Delay(1100, ct);
        }
        foreach (var e in await db.MarketEvents.Where(m => m.Latitude == null).Take(Math.Max(0, max - done)).ToListAsync(ct))
        {
            if (await LocateAsync(e.MapUrl, e.Place, ct) is { } c) { e.Latitude = c.Lat; e.Longitude = c.Lng; }
            await Task.Delay(1100, ct);
        }
        await db.SaveChangesAsync(ct);
    }
}
