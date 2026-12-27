using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shipping;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.Integrations;

public class ContratTransporteurModel(IntegrationSettings settings, RelayPointService relays) : PageModel
{
    public ShippingKind Kind { get; private set; }
    public string OfferName { get; private set; } = "";
    public DirectRelayCarrier Carrier { get; private set; }
    public string? Account { get; private set; }
    public string? ProductCode { get; private set; }
    public string? ServiceCode { get; private set; }
    public bool Configured { get; private set; }

    public async Task<IActionResult> OnGetAsync(ShippingKind? offre)
    {
        if (!SelectOffer(offre)) return NotFound();
        var saved = (await settings.GetRelayConnectionsAsync()).Direct[Kind];
        Account = saved.Account;
        ProductCode = saved.ProductCode;
        ServiceCode = saved.ServiceCode;
        Configured = saved.IsConfigured(Carrier);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(ShippingKind? offre, string? account, string? secret,
        string? productCode, string? serviceCode)
    {
        if (!SelectOffer(offre)) return NotFound();
        var saved = (await settings.GetRelayConnectionsAsync()).Direct[Kind];
        var next = new DirectRelayConnection(Carrier == DirectRelayCarrier.Colissimo ? null : account?.Trim(),
            string.IsNullOrWhiteSpace(secret) ? saved.Secret : secret.Trim(),
            Carrier == DirectRelayCarrier.Chronopost ? productCode?.Trim() : null,
            Carrier == DirectRelayCarrier.Chronopost ? serviceCode?.Trim() : null);
        if (!next.IsConfigured(Carrier) || !Valid(next.Account) || !Valid(next.Secret)
            || !Valid(next.ProductCode) || !Valid(next.ServiceCode))
            TempData["Error"] = SiteText.Pick("Renseignez les accès et les codes demandés (256 caractères maximum par champ).",
                "Enter the required credentials and codes (up to 256 characters per field).");
        else if (saved.IsConfigured(Carrier) && !string.Equals(saved.Account, next.Account, StringComparison.Ordinal)
            && string.IsNullOrWhiteSpace(secret))
            TempData["Error"] = SiteText.Pick("Si vous changez de compte, saisissez aussi la clé ou le mot de passe correspondant.",
                "If you change accounts, also enter the corresponding key or password.");
        else
        {
            await settings.SaveDirectRelayAsync(Kind, next);
            TempData["Message"] = SiteText.Pick("Contrat enregistré. Testez la recherche de relais avant de l’activer.",
                "Contract saved. Test the collection point search before enabling it.");
        }
        return Stay();
    }

    public async Task<IActionResult> OnPostTestAsync(ShippingKind? offre, string? codePostal, string? city)
    {
        if (!SelectOffer(offre)) return NotFound();
        var postalCode = codePostal?.Trim();
        if (postalCode is not { Length: 5 } || !postalCode.All(char.IsAsciiDigit)
            || (Carrier != DirectRelayCarrier.MondialRelay && string.IsNullOrWhiteSpace(city)) || !Valid(city))
        {
            TempData["Error"] = SiteText.Pick("Indiquez un code postal français et, si demandée, la ville.",
                "Enter a French postcode and the city, if requested.");
            return Stay();
        }

        var connections = await settings.GetRelayConnectionsAsync();
        if (!relays.IsAvailable(Kind, connections))
        {
            TempData["Error"] = SiteText.Pick("Enregistrez d’abord les accès au transporteur.", "Save the carrier credentials first.");
            return Stay();
        }
        var points = await relays.SearchAsync(Kind, connections, new(postalCode, city?.Trim(), WeightGrams: 1000, PreparationDays: 2),
            HttpContext.RequestAborted);
        TempData[points is { Count: > 0 } ? "Message" : "Error"] = points switch
        {
            null => SiteText.Pick("La recherche a échoué. Vérifiez les accès et les codes fournis pour ce contrat.",
                "The search failed. Check the credentials and codes supplied for this contract."),
            { Count: 0 } => SiteText.Pick("Le transporteur a répondu, mais aucun relais n’a été trouvé pour cette adresse.",
                "The carrier responded, but no points were found for this address."),
            _ => SiteText.Pick($"{points.Count} point(s) relais trouvé(s).", $"{points.Count} collection point(s) found.")
        };
        return Stay();
    }

    public async Task<IActionResult> OnPostClearAsync(ShippingKind? offre)
    {
        if (!SelectOffer(offre)) return NotFound();
        await settings.SaveDirectRelayAsync(Kind, new());
        TempData["Message"] = SiteText.Pick("Accès retirés. Cette offre n’est plus proposée à la commande.",
            "Credentials removed. This offer is no longer shown at checkout.");
        return Stay();
    }

    private bool SelectOffer(ShippingKind? offer)
    {
        if (offer is not { } kind || !RelayOffer.All.TryGetValue(kind, out var selected) || selected.DirectCarrier is not { } carrier)
            return false;
        (Kind, OfferName, Carrier) = (kind, selected.Name, carrier);
        return true;
    }

    private IActionResult Stay() => RedirectToPage(null, new { offre = Kind });
    private static bool Valid(string? value) => value is null || (value.Length <= 256 && !value.Any(char.IsControl));
}
