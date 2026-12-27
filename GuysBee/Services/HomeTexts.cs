namespace GuysBee.Services;

/// <summary>Petits textes de l'accueil : ils ont une valeur d'origine, remplaçable depuis l'administration.</summary>
public static class HomeTexts
{
    public const string Prefix = "home.";
    public const string Gallery = "home.gallery.title";

    public static readonly string[] ValueIcons = { "bee", "jar", "pin", "quality" };

    public static string ValueTitle(int number) => $"home.value{number}.title";
    public static string ValueText(int number) => $"home.value{number}.text";

    private static readonly Dictionary<string, (string French, string English)> Defaults = new()
    {
        [ValueTitle(1)] = ("Miel artisanal", "Craft honey"),
        [ValueText(1)] = ("De la fleur au pot", "From flower to jar"),
        [ValueTitle(2)] = ("Apiculteur Récoltant", "Beekeeper and honey producer"),
        [ValueText(2)] = ("Le goût du miel pur", "The taste of pure honey"),
        [ValueTitle(3)] = ("Production locale", "Locally produced"),
        [ValueText(3)] = ("Dans les monts du Lyonnais", "In the Monts du Lyonnais"),
        [ValueTitle(4)] = ("Engagement qualité", "Commitment to quality"),
        [ValueText(4)] = ("L’amour du travail bien fait", "Pride in a job well done"),
        [Gallery] = ("Vie de la ruche", "Life in the hive")
    };

    public static bool Exists(string key) => Defaults.ContainsKey(key);

    /// <summary>Clé du réglage selon la langue affichée.</summary>
    public static string SettingKey(string key) => SiteText.IsEnglish ? key + ".en" : key;

    public static string Get(IReadOnlyDictionary<string, string>? settings, string key)
    {
        var custom = settings?.GetValueOrDefault(SettingKey(key));
        if (!string.IsNullOrWhiteSpace(custom)) return custom;
        var (french, english) = Defaults[key];
        return SiteText.Pick(french, english);
    }
}
