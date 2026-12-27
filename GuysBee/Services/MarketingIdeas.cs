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

public sealed record MarketingIdeaDefinition(MarketingIdea Idea, string Title, string TitleEn, string Location, string LocationEn)
{
    public string DisplayTitle => SiteText.Pick(Title, TitleEn);
    public string DisplayLocation => SiteText.Pick(Location, LocationEn);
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

    [JsonIgnore]
    public bool HasTastingDetails => !string.IsNullOrWhiteSpace(Label) || !string.IsNullOrWhiteSpace(Texture)
        || !string.IsNullOrWhiteSpace(TastingNotes) || !string.IsNullOrWhiteSpace(Description);
}

public static class MarketingIdeas
{
    public static IReadOnlyList<MarketingIdeaDefinition> All { get; } =
    [
        new(MarketingIdea.Tasting, "Quel miel choisir ?", "Which honey should I choose?", "Fiches miel et catalogue", "Honey pages and catalogue"),
        new(MarketingIdea.HomeLinks, "Par où commencer ?", "Where to start?", "Accueil", "Home"),
        new(MarketingIdea.Harvest, "Le miel de cette récolte", "Honey from this harvest", "Accueil", "Home"),
        new(MarketingIdea.Gifts, "Un cadeau pour chaque occasion", "A gift for every occasion", "Catalogue · Idées cadeaux", "Catalogue · Gift ideas"),
        new(MarketingIdea.NextMarket, "Retrouvez-nous au prochain marché", "Find us at the next market", "Où nous trouver", "Where to find us"),
        new(MarketingIdea.Sponsorship, "Ce que la personne recevra", "What the recipient will get", "Parrainage", "Sponsorship"),
        new(MarketingIdea.Event, "Des petits pots pour vos invités", "Little jars for your guests", "Prestations", "Services"),
        new(MarketingIdea.FamilyVisit, "Ma première visite au rucher", "My first visit to the apiary", "Animations", "Workshops"),
        new(MarketingIdea.Newsletter, "La lettre du rucher", "News from the apiary", "Newsletter et bas de page", "Newsletter and footer"),
        new(MarketingIdea.ProductQr, "QR codes pour vos pots et cartes", "QR codes for your jars and cards", "Administration · PNG à imprimer", "Administration · Printable PNG")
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
