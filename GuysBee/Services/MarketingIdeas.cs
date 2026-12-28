using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public enum MarketingIdea
{
    Tasting, HomeLinks, Harvest, Gifts, NextMarket, Sponsorship, Event, FamilyVisit, Newsletter, ProductQr
}

public sealed record MarketingIdeaDefinition(
    MarketingIdea Idea, string Title, string TitleEn, string Location, string LocationEn,
    string Description, string DescriptionEn, string Impact, string ImpactEn)
{
    public string DisplayTitle => SiteText.Pick(Title, TitleEn);
    public string DisplayLocation => SiteText.Pick(Location, LocationEn);
    public string DisplayDescription => SiteText.Pick(Description, DescriptionEn);
    public string DisplayImpact => SiteText.Pick(Impact, ImpactEn);
}

public sealed class MarketingIdeaContent
{
    public bool Enabled { get; set; }
    [StringLength(100)] public string? Title { get; set; }
    [StringLength(100)] public string? TitleEn { get; set; }
    [StringLength(1500)] public string? Body { get; set; }
    [StringLength(1500)] public string? BodyEn { get; set; }
    public int? ProductId { get; set; }
    public int? MediaId { get; set; }
    [StringLength(7)] public string? HarvestMonth { get; set; }
    [StringLength(250)] public string? PublicOrigin { get; set; }
    public List<MarketingIdeaRow> Rows { get; set; } = [];
}

public sealed class MarketingIdeaRow
{
    public int? ProductId { get; set; }
    [StringLength(100)] public string? Label { get; set; }
    [StringLength(100)] public string? LabelEn { get; set; }
    [StringLength(100)] public string? Texture { get; set; }
    [StringLength(250)] public string? TastingNotes { get; set; }
    [StringLength(250)] public string? Description { get; set; }
    [StringLength(250)] public string? DescriptionEn { get; set; }

    [JsonIgnore]
    public bool HasTastingDetails => !string.IsNullOrWhiteSpace(Label) || !string.IsNullOrWhiteSpace(Texture)
        || !string.IsNullOrWhiteSpace(TastingNotes) || !string.IsNullOrWhiteSpace(Description);
}

public static class MarketingIdeas
{
    public static IReadOnlyList<MarketingIdeaDefinition> All { get; } =
    [
        new(MarketingIdea.Tasting, "Quel miel choisir ?", "Which honey should I choose?", "Fiches miel et catalogue", "Honey pages and catalogue",
            "Aidez les visiteurs à choisir un miel grâce à des repères d’intensité, de texture, de goût et de dégustation.",
            "Help visitors choose a honey with notes on intensity, texture, flavour and pairings.",
            "Les repères apparaissent sur chaque fiche renseignée. Dès que deux miels visibles ont des repères, un comparatif apparaît aussi dans le catalogue.",
            "Notes appear on each honey page you complete. Once two visible honeys have notes, a comparison also appears in the catalogue."),
        new(MarketingIdea.HomeLinks, "Par où commencer ?", "Where to start?", "Accueil", "Home",
            "Donnez trois points de départ aux personnes qui découvrent le site : choisir un miel, trouver un marché ou chercher un cadeau.",
            "Give new visitors three ways to get started: choose a honey, find a market or look for a gift.",
            "Trois raccourcis s’ajoutent sur l’accueil. Le menu principal ne change pas.",
            "Three shortcuts appear on the home page. The main menu stays the same."),
        new(MarketingIdea.Harvest, "Le miel de cette récolte", "Honey from this harvest", "Accueil", "Home",
            "Présentez un miel de saison en racontant sa miellée ou son extraction, avec une photo et le mois de récolte.",
            "Feature a seasonal honey by sharing its story, a photo and the harvest month.",
            "L’accueil affiche votre présentation et un lien vers la fiche du miel. Le bloc n’apparaît que si la photo est publiée et qu’un format est en stock.",
            "The home page shows your feature and a link to the honey page. It only appears while the photo is published and a jar size is in stock."),
        new(MarketingIdea.Gifts, "Un cadeau pour chaque occasion", "A gift for every occasion", "Catalogue · Idées cadeaux", "Catalogue · Gift ideas",
            "Associez un produit ou un parrainage à une occasion, par exemple pour remercier ou faire découvrir vos miels.",
            "Match a product or sponsorship to an occasion, such as saying thank you or introducing someone to your honey.",
            "La page Idées cadeaux ajoute des suggestions par occasion, avec un lien vers chaque produit ou vers le parrainage.",
            "The Gift ideas page adds suggestions by occasion, with a link to each product or to sponsorship."),
        new(MarketingIdea.NextMarket, "Retrouvez-nous au prochain marché", "Find us at the next market", "Où nous trouver", "Where to find us",
            "Aidez les visiteurs à repérer votre prochain marché sans parcourir tout l’agenda.",
            "Help visitors find your next market without reading through the whole calendar.",
            "Un encadré annonce le prochain marché visible dans l’agenda, avec ses horaires, son lieu et son itinéraire si ces informations sont renseignées. Sans prochain marché, l’encadré n’apparaît pas.",
            "A box highlights the next visible market, with its times, location and directions where available. If there is no upcoming market, the box is hidden."),
        new(MarketingIdea.Sponsorship, "Ce que la personne recevra", "What the recipient will get", "Parrainage", "Sponsorship",
            "Montrez ce que l’on offre vraiment avec un parrainage : certificat, pots ou nouvelles du rucher, selon la formule.",
            "Show what a sponsorship gift actually includes: a certificate, jars or hive news, depending on the plan.",
            "Une présentation s’affiche avant les formules, avec un lien pour les consulter. Les formules et leurs prix ne changent pas.",
            "An introduction appears before the plans, with a link to view them. The plans and prices stay the same."),
        new(MarketingIdea.Event, "Des petits pots pour vos invités", "Little jars for your guests", "Prestations", "Services",
            "Montrez une réalisation et les options proposées pour des petits pots de mariage, de baptême ou d’autres événements.",
            "Show a past example and the options available for small jars for weddings, christenings or other events.",
            "La page Prestations affiche votre exemple avec sa photo et un bouton vers une demande de devis adaptée aux petits pots.",
            "The Services page shows your example and photo, with a button to a quote form for small jars."),
        new(MarketingIdea.FamilyVisit, "Ma première visite au rucher", "My first visit to the apiary", "Animations", "Workshops",
            "Répondez aux questions des familles avant leur visite : âge conseillé, durée, programme et solution en cas de mauvais temps.",
            "Answer families’ questions before their visit: recommended ages, duration, what to expect and what happens in bad weather.",
            "Un encadré apparaît avant les animations, avec un lien vers les dates. Il ne change ni les créneaux ni les réservations.",
            "A box appears above the workshops, with a link to the dates. It does not change time slots or bookings."),
        new(MarketingIdea.Newsletter, "La lettre du rucher", "News from the apiary", "Newsletter et bas de page", "Newsletter and footer",
            "Expliquez ce que les abonnés recevront, par exemple des nouvelles des récoltes et les dates de vos marchés.",
            "Explain what subscribers will receive, such as harvest news and market dates.",
            "Le titre et le texte d’inscription changent sur la page Newsletter et en bas du site. Si les inscriptions sont coupées, cette idée ne les réactive pas.",
            "The signup title and copy change on the Newsletter page and in the footer. This idea does not turn signup back on if it is disabled."),
        new(MarketingIdea.ProductQr, "QR codes pour vos pots et cartes", "QR codes for your jars and cards", "Administration · PNG à imprimer", "Administration · Printable PNG",
            "Téléchargez un QR code à imprimer sur un pot ou une carte : il peut ouvrir une fiche produit ou un lien de votre choix.",
            "Download a printable QR code for a jar or card that opens a product page or a link of your choice.",
            "Rien n’est ajouté aux pages publiques. Le QR code imprimé ouvre le lien choisi au moment du téléchargement.",
            "Nothing is added to the public pages. The printed QR code opens the link chosen at download.")
    ];

    public static string Key(MarketingIdea idea) => $"marketingIdea.{idea}";

    public static MarketingIdeaContent Read(string? value) =>
        value is null ? new() : JsonSerializer.Deserialize<MarketingIdeaContent>(value) ?? new();

    public static async Task<MarketingIdeaContent> LoadAsync(AppDbContext db, MarketingIdea idea, CancellationToken ct)
    {
        var key = Key(idea);
        return Read(await db.SiteSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).SingleOrDefaultAsync(ct));
    }

    public static async Task SaveAsync(AppDbContext db, MarketingIdea idea, MarketingIdeaContent input, CancellationToken ct)
    {
        var key = Key(idea);
        var value = JsonSerializer.Serialize(input);
        var setting = await db.SiteSettings.SingleOrDefaultAsync(s => s.Key == key, ct);
        if (setting is null) db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        else setting.Value = value;
        await db.SaveChangesAsync(ct);
    }

    public static int RowCount(MarketingIdea idea) => idea switch
    {
        MarketingIdea.Tasting => 6,
        MarketingIdea.HomeLinks or MarketingIdea.Gifts => 3,
        _ => 0
    };

    public static bool HasPhoto(MarketingIdea idea) => idea is MarketingIdea.Harvest or MarketingIdea.Sponsorship or MarketingIdea.Event;

    public static string? NormalizePublicOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.HostNameType == UriHostNameType.Dns
        && !uri.IsLoopback && uri.Host.Contains('.') && !uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
        && uri.UserInfo.Length == 0 && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.Fragment.Length == 0
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
}
