namespace GuysBee.Services;

/// <summary>Couleur des boutons du site, choisie dans la page « Thème du site ».</summary>
public static class ButtonColor
{
    public const string Key = "site.buttonColor";
    /// <summary>Valeur par défaut, reprise dans buttons.css.</summary>
    public const string Default = "#ffc531";
    public const string DarkText = "#2b2118";

    public static readonly IReadOnlyList<(string Hex, string Name, string NameEn)> Palette =
    [
        (Default, "Miel vif", "Bright honey"),
        ("#ffd60a", "Soleil", "Sunshine"),
        ("#ff9f1c", "Abricot", "Apricot"),
        ("#c8321f", "Coquelicot", "Poppy"),
        ("#b0245a", "Framboise", "Raspberry"),
        ("#6a4c9c", "Lavande", "Lavender"),
        ("#3b7a3a", "Feuille", "Leaf"),
        ("#1d6fb8", "Ciel", "Sky"),
        ("#4a2f1b", "Châtaigne", "Chestnut"),
        ("#e9d497", "Sable doux", "Soft sand")
    ];

    public static string Read(string? value) => Holidays.IsColor(value) ? value! : Default;

    /// <summary>Texte sombre ou clair, selon ce qui reste lisible sur la couleur (WCAG AA).</summary>
    public static string TextOn(string color) =>
        Holidays.Readable(color, DarkText) ? DarkText
        : Holidays.Readable(color, "#ffffff") ? "#ffffff"
        : "#000000";

    public static string CssVariables(string color)
    {
        var text = TextOn(color);
        // Au survol, la couleur s'éloigne de celle du texte pour rester lisible.
        var tint = text == "#ffffff" ? "#000000" : "#ffffff";
        return $"--gb-btn-soft: {color}; --gb-btn-text: {text}; --gb-btn-tint: {tint};";
    }
}
