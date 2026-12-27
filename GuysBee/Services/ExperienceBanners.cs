using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public sealed class ExperienceBanner
{
    public string Kicker { get; set; } = "";
    public string KickerEn { get; set; } = "";
    public string Title { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string Lead { get; set; } = "";
    public string LeadEn { get; set; } = "";
    public string ButtonLabel { get; set; } = "";
    public string ButtonLabelEn { get; set; } = "";
    public string ButtonUrl { get; set; } = "";
}

public static class ExperienceBanners
{
    public const string Parrainage = "parrainage";
    public const string Animations = "animations";
    public const string Prestations = "prestations";

    public static async Task<ExperienceBanner> LoadAsync(AppDbContext db, string pageKey)
    {
        var defaults = Defaults(pageKey);
        var prefix = Prefix(pageKey);
        var values = await db.SiteSettings.AsNoTracking()
            .Where(s => s.Key.StartsWith(prefix))
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        string Value(string name, string fallback) =>
            values.TryGetValue(prefix + name, out var value) ? value : fallback;

        return new ExperienceBanner
        {
            Kicker = Value("kicker", defaults.Kicker),
            KickerEn = Value("kickerEn", defaults.KickerEn),
            Title = Value("title", defaults.Title),
            TitleEn = Value("titleEn", defaults.TitleEn),
            Lead = Value("lead", defaults.Lead),
            LeadEn = Value("leadEn", defaults.LeadEn),
            ButtonLabel = Value("buttonLabel", defaults.ButtonLabel),
            ButtonLabelEn = Value("buttonLabelEn", defaults.ButtonLabelEn),
            ButtonUrl = Value("buttonUrl", defaults.ButtonUrl)
        };
    }

    public static async Task SaveAsync(AppDbContext db, string pageKey, ExperienceBanner banner)
    {
        static string Clean(string? value) => value?.Trim() ?? "";
        var values = new Dictionary<string, string>
        {
            ["kicker"] = Clean(banner.Kicker),
            ["kickerEn"] = Clean(banner.KickerEn),
            ["title"] = Clean(banner.Title),
            ["titleEn"] = Clean(banner.TitleEn),
            ["lead"] = Clean(banner.Lead),
            ["leadEn"] = Clean(banner.LeadEn),
            ["buttonLabel"] = Clean(banner.ButtonLabel),
            ["buttonLabelEn"] = Clean(banner.ButtonLabelEn),
            ["buttonUrl"] = Clean(banner.ButtonUrl)
        };
        var keys = values.Keys.Select(name => Prefix(pageKey) + name).ToList();
        var existing = await db.SiteSettings.Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key);

        foreach (var (name, value) in values)
        {
            var key = Prefix(pageKey) + name;
            if (existing.TryGetValue(key, out var setting)) setting.Value = value;
            else db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        }
        await db.SaveChangesAsync();
    }

    private static string Prefix(string pageKey) => "experience." + pageKey + ".";

    private static ExperienceBanner Defaults(string pageKey) => pageKey switch
    {
        Parrainage => new ExperienceBanner
        {
            Kicker = "Un lien vivant avec la ruche",
            KickerEn = "A living link with the hive",
            Title = "Parrainez une ruche, suivez sa saison",
            TitleEn = "Adopt a hive, follow its season",
            Lead = "Partagez la vie du rucher et recevez des nouvelles, des photos et des contreparties choisies selon votre formule.",
            LeadEn = "Take part in the life of the apiary and receive stories, photos and rewards shaped by the chosen offer.",
            ButtonLabel = "Découvrir les formules",
            ButtonLabelEn = "Discover the plans",
            ButtonUrl = "/Parrainage#offres"
        },
        Animations => new ExperienceBanner
        {
            Kicker = "Rencontrer, découvrir, transmettre",
            KickerEn = "Meet, discover, share",
            Title = "Vivez un moment au rucher",
            TitleEn = "Share a moment at the apiary",
            Lead = "Visites guidées et présentations en groupe pour découvrir les abeilles, l'apiculteur et la vie du rucher.",
            LeadEn = "Guided hive visits and group presentations to discover the bees, the beekeeper and life in the apiary.",
            ButtonLabel = "Ouvrir le calendrier",
            ButtonLabelEn = "Open the calendar"
        },
        Prestations => new ExperienceBanner
        {
            Kicker = "Du rucher à vos moments précieux",
            KickerEn = "From the apiary to your special moments",
            ButtonLabel = "Parler de votre projet",
            ButtonLabelEn = "Tell us about your plans",
            ButtonUrl = "/Contact"
        },
        _ => throw new ArgumentOutOfRangeException(nameof(pageKey), pageKey, "Page « Vivre la ruche » inconnue.")
    };
}
