using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.Integrations;

public class IndexModel : PageModel
{
    private readonly IntegrationSettings _settings;
    private readonly IntegrationConnector _connector;

    public IndexModel(IntegrationSettings settings, IntegrationConnector connector)
    {
        _settings = settings;
        _connector = connector;
    }

    [BindProperty] public PayPalSettings PayPal { get; set; } = new();
    [BindProperty] public InvoiceSettings Invoice { get; set; } = new();
    [BindProperty] public ColissimoSettings Colissimo { get; set; } = new();
    [BindProperty] public string? PayPalSecret { get; set; }
    [BindProperty] public string? ColissimoPassword { get; set; }

    // Nombres reçus en texte : une saisie illisible est signalée au lieu d'être remplacée en silence.
    [BindProperty(Name = "Invoice.VatRate")] public string? VatRateText { get; set; }
    [BindProperty(Name = "Colissimo.ParcelTareGrams")] public string? TareText { get; set; }
    [BindProperty(Name = "Colissimo.MaxParcelGrams")] public string? MaxWeightText { get; set; }
    [BindProperty(Name = "Colissimo.InsuranceAboveAmount")] public string? InsuranceText { get; set; }

    public bool PayPalHasSecret { get; private set; }
    public bool ColissimoHasPassword { get; private set; }

    public record SectionStatus(string Chip, string ChipClass, string Text);
    public SectionStatus PayPalStatus { get; private set; } = new("", "", "");
    public SectionStatus InvoiceStatus { get; private set; } = new("", "", "");
    public SectionStatus ColissimoStatus { get; private set; } = new("", "", "");

    /// <summary>Partie dépliée à l'affichage : paypal, factures ou colissimo.</summary>
    public string? OpenSection { get; private set; }

    /// <summary>Identifiants des champs dont la saisie n'a pas pu être lue.</summary>
    public HashSet<string> Invalid { get; } = new();

    public async Task OnGetAsync(string? onglet)
    {
        OpenSection = onglet == "facturation" ? "factures" : onglet;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        PayPal = await _settings.GetPayPalAsync();
        Invoice = await _settings.GetInvoiceAsync();
        Colissimo = await _settings.GetColissimoAsync();
        PayPalHasSecret = !string.IsNullOrEmpty(PayPal.Secret);
        ColissimoHasPassword = !string.IsNullOrEmpty(Colissimo.Password);
        PayPalStatus = DescribePayPal(PayPal);
        InvoiceStatus = DescribeInvoice(Invoice);
        ColissimoStatus = DescribeColissimo(Colissimo);
        PayPal.Secret = "";
        Colissimo.Password = "";
        VatRateText = Invoice.VatRate.ToString("0.##");
        TareText = Colissimo.ParcelTareGrams.ToString();
        MaxWeightText = Colissimo.MaxParcelGrams.ToString();
        InsuranceText = Colissimo.InsuranceAboveAmount?.ToString("0.00");
    }

    private static SectionStatus DescribePayPal(PayPalSettings s)
    {
        if (!s.Enabled)
            return Off(SiteText.Pick("PayPal n'est pas encore activé.", "PayPal is not switched on yet."));
        if (!s.IsConfigured)
            return Warn(SiteText.Pick("À compléter", "Incomplete"), SiteText.Pick("Il manque vos identifiants PayPal.", "Your PayPal credentials are missing."));
        if (!s.IsLive)
            return Warn(SiteText.Pick("Essai", "Test"), SiteText.Pick("Mode essai : aucun vrai paiement n'est encaissé.", "Test mode: no real payments are taken."));
        return On(SiteText.Pick("Actif", "Active"), SiteText.Pick("Vos clients peuvent payer avec PayPal.", "Customers can pay with PayPal."));
    }

    private static SectionStatus DescribeInvoice(InvoiceSettings s)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(s.AddressLine)) missing.Add(SiteText.Pick("l'adresse", "address"));
        if (string.IsNullOrWhiteSpace(s.Siret)) missing.Add(SiteText.Pick("le numéro SIRET", "SIRET number"));
        if (!s.VatExempt && string.IsNullOrWhiteSpace(s.VatNumber)) missing.Add(SiteText.Pick("le numéro de TVA", "VAT number"));
        return missing.Count == 0
            ? On(SiteText.Pick("Complète", "Complete"), SiteText.Pick("Vos factures ont les informations nécessaires.", "Your invoices have the required details."))
            : Warn(SiteText.Pick("À compléter", "Incomplete"), SiteText.Pick($"Il manque : {string.Join(", ", missing)}.", $"Missing: {string.Join(", ", missing)}."));
    }

    private static SectionStatus DescribeColissimo(ColissimoSettings s)
    {
        if (!s.Enabled)
            return Off(SiteText.Pick("Les réglages Colissimo ne sont pas activés.", "Colissimo settings are not switched on."));
        if (s.RelayWidgetEnabled && !s.HasCredentials)
            return Warn(SiteText.Pick("À compléter", "Incomplete"), SiteText.Pick("La carte des points relais attend votre numéro de contrat et votre mot de passe.", "The collection point map needs your contract number and password."));
        return On(SiteText.Pick("Actif", "Active"), s.RelayWidgetEnabled
            ? SiteText.Pick("La carte des points relais est proposée à vos clients.", "Customers see the collection point map.")
            : SiteText.Pick("Limites des colis appliquées, sans carte des points relais.", "Parcel limits apply, without the collection point map."));
    }

    private static SectionStatus On(string chip, string text) => new(chip, "gb-ux-chip-on", text);
    private static SectionStatus Warn(string chip, string text) => new(chip, "gb-ux-chip-warn", text);
    private static SectionStatus Off(string text) => new(SiteText.Pick("Inactif", "Inactive"), "gb-ux-chip-off", text);

    // Reste sur la même partie après un enregistrement ou un test.
    private IActionResult Stay(string onglet, string anchor) => RedirectToPage(null, null, new { onglet }, anchor);

    private async Task<bool> ReadInvoiceAsync()
    {
        var text = VatRateText?.Replace("%", "");
        if (string.IsNullOrWhiteSpace(text) && Invoice.VatExempt)
        {
            Invoice.VatRate = (await _settings.GetInvoiceAsync()).VatRate;
            return true;
        }
        if (!AdminInput.TryPrice(text, out var rate) || rate > 100) return false;
        Invoice.VatRate = rate;
        return true;
    }

    private bool ReadColissimo()
    {
        static string Compact(string? text) => string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c)));

        if (AdminInput.TryCount(Compact(TareText), out var tare)) Colissimo.ParcelTareGrams = tare;
        else Invalid.Add("co-tare");

        if (AdminInput.TryCount(Compact(MaxWeightText), out var max)) Colissimo.MaxParcelGrams = max;
        else Invalid.Add("co-max");

        if (string.IsNullOrWhiteSpace(InsuranceText)) Colissimo.InsuranceAboveAmount = null;
        else if (AdminInput.TryPrice(InsuranceText, out var amount)) Colissimo.InsuranceAboveAmount = amount;
        else Invalid.Add("co-ins");

        return Invalid.Count == 0;
    }

    private async Task<IActionResult> InvoiceErrorAsync()
    {
        var typed = Invoice;
        var rate = VatRateText;
        await LoadAsync();
        Invoice = typed;
        VatRateText = rate;
        Invalid.Add("inv-rate");
        OpenSection = "factures";
        TempData["Error"] = SiteText.Pick(
            "Rien n'a été enregistré. Indiquez le taux de TVA en chiffres, entre 0 et 100 (par exemple 5,5).",
            "Nothing was saved. Enter the VAT rate as a number from 0 to 100 (for example 5.5).");
        return Page();
    }

    private async Task<IActionResult> ColissimoErrorAsync()
    {
        var typed = Colissimo;
        var tare = TareText;
        var max = MaxWeightText;
        var insurance = InsuranceText;
        await LoadAsync();
        Colissimo = typed;
        TareText = tare;
        MaxWeightText = max;
        InsuranceText = insurance;
        OpenSection = "colissimo";
        TempData["Error"] = SiteText.Pick(
            "Rien n'a été enregistré. Dans les options avancées, indiquez les poids en grammes (par exemple 250) et le montant à assurer en euros (par exemple 50,00 ; laissez vide pour ne pas assurer).",
            "Nothing was saved. In the advanced options, enter weights in grams (for example 250) and the insurance amount in euros (for example 50.00, or leave blank for no insurance).")
            + (string.IsNullOrWhiteSpace(ColissimoPassword) ? "" : SiteText.Pick(" Pensez à retaper le mot de passe.", " Please type the password again."));
        return Page();
    }

    public async Task<IActionResult> OnPostPayPalAsync()
    {
        await _settings.SavePayPalAsync(PayPal, PayPalSecret);
        TempData["Message"] = SiteText.Pick("Réglages PayPal enregistrés.", "PayPal settings saved.");
        return Stay("paypal", "paypal");
    }

    public async Task<IActionResult> OnPostTestPayPalAsync()
    {
        await _settings.SavePayPalAsync(PayPal, PayPalSecret);
        var result = await _connector.TestPayPalAsync(await _settings.GetPayPalAsync());
        TempData[result.Ok ? "Message" : "Error"] = ConnectionLabel(result);
        return Stay("paypal", "paypal");
    }

    public async Task<IActionResult> OnPostClearPayPalSecretAsync()
    {
        await _settings.ClearPayPalSecretAsync();
        TempData["Message"] = SiteText.Pick("Clé secrète PayPal supprimée.", "PayPal secret key deleted.");
        return Stay("paypal", "paypal");
    }

    public async Task<IActionResult> OnPostInvoiceAsync()
    {
        if (!await ReadInvoiceAsync()) return await InvoiceErrorAsync();
        await _settings.SaveInvoiceAsync(Invoice);
        TempData["Message"] = SiteText.Pick("Informations de facturation enregistrées.", "Invoice details saved.");
        return Stay("factures", "facturation");
    }

    public async Task<IActionResult> OnPostColissimoAsync()
    {
        if (!ReadColissimo()) return await ColissimoErrorAsync();
        await _settings.SaveColissimoAsync(Colissimo, ColissimoPassword);
        TempData["Message"] = SiteText.Pick("Réglages Colissimo et points relais enregistrés.", "Colissimo and collection point settings saved.");
        return Stay("colissimo", "colissimo");
    }

    public async Task<IActionResult> OnPostTestColissimoAsync()
    {
        if (!ReadColissimo()) return await ColissimoErrorAsync();
        await _settings.SaveColissimoAsync(Colissimo, ColissimoPassword);
        var result = await _connector.TestColissimoAsync(await _settings.GetColissimoAsync());
        TempData[result.Ok ? "Message" : "Error"] = ConnectionLabel(result);
        return Stay("colissimo", "colissimo");
    }

    public async Task<IActionResult> OnPostClearColissimoPasswordAsync()
    {
        await _settings.ClearColissimoPasswordAsync();
        TempData["Message"] = SiteText.Pick("Mot de passe Colissimo supprimé.", "Colissimo password deleted.");
        return Stay("colissimo", "colissimo");
    }

    // The shared connector returns display text rather than a result code.
    private static string ConnectionLabel(ConnectionResult result) => SiteText.Pick(result.Message, result.Message switch
    {
        "Renseignez l'identifiant client et la clé secrète PayPal." => "Enter the PayPal client ID and secret key.",
        "Connexion PayPal réussie en mode réel." => "Connected to PayPal in live mode.",
        "Connexion PayPal réussie en mode test (sandbox)." => "Connected to PayPal in test mode (sandbox).",
        "PayPal a refusé les identifiants en mode réel. Vérifiez qu'ils correspondent bien à ce mode." => "PayPal rejected the credentials in live mode. Check that you are using live credentials.",
        "PayPal a refusé les identifiants en mode test (sandbox). Vérifiez qu'ils correspondent bien à ce mode." => "PayPal rejected the credentials in test mode. Check that you are using sandbox credentials.",
        "Impossible de joindre PayPal pour le moment. Réessayez dans un instant." => "PayPal could not be reached. Try again shortly.",
        "Renseignez le numéro de contrat et le mot de passe Colissimo." => "Enter the Colissimo contract number and password.",
        "Colissimo a refusé les identifiants. Vérifiez le numéro de contrat et le mot de passe." => "Colissimo rejected the credentials. Check the contract number and password.",
        "Colissimo n'a pas fourni d'accès au choix de point relais pour ce contrat." => "Colissimo did not provide access to collection point selection for this contract.",
        "Connexion Colissimo réussie." => "Connected to Colissimo.",
        "Impossible de joindre Colissimo pour le moment. Réessayez dans un instant." => "Colissimo could not be reached. Try again shortly.",
        _ => result.Ok ? "Connection test passed." : "Connection test failed."
    });
}
