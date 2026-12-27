using System.Text.Encodings.Web;
using System.Text.Json;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Html;
using static GuysBee.Services.SiteText;

namespace GuysBee.Services;

public sealed record LiveField(string Context, string Label, string Value, string Kind, int Id, string Type, bool Required, int Max);

/// <summary>
/// Retouche en direct de l'accueil : pendant l'aperçu de l'administration, les blocs signalent leurs éléments
/// modifiables. Pour les visiteurs, aucune de ces méthodes n'écrit quoi que ce soit.
/// </summary>
public sealed class HomeLive(IHttpContextAccessor accessor)
{
    public const string Query = "gbRetouche";

    private readonly Dictionary<string, LiveField> _fields = new();
    private bool? _active;

    public bool Active => _active ??= accessor.HttpContext is { } context
        && context.Request.Path == "/"
        && context.Request.Query[Query] == "1"
        && context.User.IsInRole(DbInitializer.AdminRole);

    /// <summary>Un élément que l'on peut toucher.</summary>
    public IHtmlContent Item(string title, string? note = null) =>
        Active ? Attribute("data-gb-item", title) + Attribute("data-gb-note", note) : HtmlString.Empty;

    /// <summary>Signale que le contenu de la balise est ce champ.</summary>
    public IHtmlContent Field(string key, string context, string label, string? value, string kind, int id,
        string type = "text", bool required = true, int max = 150, string? whenEmpty = null)
    {
        if (!Register(key, context, label, value, kind, id, type, required, max)) return HtmlString.Empty;
        return Attribute("data-gb-field", key) + Attribute("data-gb-empty", whenEmpty);
    }

    /// <summary>Champ modifiable mais non affiché (texte vide, détail d'un prix).</summary>
    public string? Hidden(string key, string context, string label, string? value, string kind, int id,
        string type = "text", bool required = true, int max = 150) =>
        Register(key, context, label, value, kind, id, type, required, max) ? key : null;

    public IHtmlContent More(params string?[] keys) => Keys("data-gb-more", keys);

    /// <summary>Le plus petit de ces prix est affiché dans la balise.</summary>
    public IHtmlContent Min(params string?[] keys) => Keys("data-gb-min", keys);

    /// <summary>Autre affichage d'un champ déjà signalé.</summary>
    public IHtmlContent Shows(string key) => Active && _fields.ContainsKey(key) ? Attribute("data-gb-field", key) : HtmlString.Empty;

    /// <summary>Entoure le texte d'une balise seulement pendant l'aperçu : la page publique reste identique.</summary>
    public IHtmlContent Wrap(IHtmlContent attribute, string text)
    {
        var encoded = HtmlEncoder.Default.Encode(text);
        return attribute == HtmlString.Empty ? new HtmlString(encoded) : new HtmlString($"<span{attribute}>{encoded}</span>");
    }

    /* ---------- Titres des blocs ---------- */

    public IHtmlContent Title(HomeSection? block) => block is null ? HtmlString.Empty
        : Field($"section:{block.Id}:title", Context(block), Pick("Titre", "Title"), Pick(block.Title, block.TitleEn), "section.title", block.Id);

    public IHtmlContent Subtitle(HomeSection? block) => SubtitleKey(block) is { } key ? Shows(key) : HtmlString.Empty;

    public string? SubtitleKey(HomeSection? block) => block is null ? null
        : Hidden($"section:{block.Id}:subtitle", Context(block), Pick("Sous-titre", "Subtitle"), Pick(block.Subtitle, block.SubtitleEn),
            "section.subtitle", block.Id, required: false, max: 250);

    public static string Context(HomeSection block) => Areas.Admin.Pages.Accueil.IndexModel.KindLabel(block.Kind);

    /* ---------- Pots ---------- */

    /// <summary>Signale le nom et le prix d'un pot ; rend les clés (vides hors aperçu).</summary>
    public string?[] Variant(ProductVariant variant, string product)
    {
        if (!Active) return [];
        var promo = variant.IsOnPromo(DateTime.Now);
        var format = Pick(variant.Label, variant.LabelEn);
        var context = $"{product} · {format}";
        return
        [
            Hidden($"format:{variant.Id}", product, Pick("Format", "Size"), format, "format", variant.Id, max: 60),
            Hidden($"price:{variant.Id}", context, promo ? Pick("Prix en promotion (€)", "Offer price (€)") : Pick("Prix (€)", "Price (€)"),
                variant.EffectivePrice(DateTime.Now).ToString("0.00"), promo ? "promo" : "price", variant.Id, "price"),
            promo ? Hidden($"old:{variant.Id}", context, Pick("Prix habituel, barré (€)", "Usual price, struck through (€)"),
                variant.Price.ToString("0.00"), "price", variant.Id, "price") : null
        ];
    }

    public IHtmlContent Script() => Active
        ? new HtmlString($"<script type=\"application/json\" id=\"gbHomeLiveData\">{JsonSerializer.Serialize(_fields, JsonSerializerOptions.Web)}</script>")
        : HtmlString.Empty;

    private bool Register(string key, string context, string label, string? value, string kind, int id, string type, bool required, int max)
    {
        if (!Active) return false;
        _fields.TryAdd(key, new LiveField(context, label, value ?? "", kind, id, type, required, max));
        return true;
    }

    private IHtmlContent Keys(string name, string?[] keys)
    {
        var present = string.Join(' ', keys.Where(k => k is not null));
        return Active && present.Length > 0 ? Attribute(name, present) : HtmlString.Empty;
    }

    private static Markup Attribute(string name, string? value) =>
        new(value is null ? "" : $" {name}=\"{HtmlEncoder.Default.Encode(value)}\"");

    private sealed class Markup(string html) : IHtmlContent
    {
        public static Markup operator +(Markup a, Markup b) => new(a.ToString() + b);
        public override string ToString() => html;
        public void WriteTo(TextWriter writer, HtmlEncoder encoder) => writer.Write(html);
    }
}
