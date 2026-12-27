using System.Text.Json;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.Carte;

/// <summary>Présentation de la carte enregistrée sous un nom (ex. « Noël ») ; les prix viennent toujours du site.</summary>
public record CardTemplate(string Name, JsonElement Settings);
public record CardTemplateRequest(string? Name, JsonElement Settings);
public record CardTemplateResult(bool Ok, string Message, List<CardTemplate> Templates);

public static class CardTemplates
{
    public const string SettingKey = "carte.templates";
    public const int MaxCount = 20;
    public const int MaxNameLength = 40;
    private const int MaxSettingsLength = 16_000;

    public static List<CardTemplate> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<CardTemplate>>(json, JsonSerializerOptions.Web) ?? new(); }
        catch (JsonException) { return new(); }
    }

    /// <summary>Enregistre (ou remplace) le modèle portant ce nom.</summary>
    public static async Task<CardTemplateResult> SaveAsync(AppDbContext db, CardTemplateRequest? request)
    {
        var (setting, templates) = await LoadAsync(db);
        var name = request?.Name?.Trim() ?? "";
        if (name.Length == 0)
            return new(false, Pick("Donnez un nom à ce modèle.", "Give this template a name."), templates);
        if (name.Length > MaxNameLength)
            return new(false, Pick("Ce nom est trop long.", "This name is too long."), templates);
        if (request!.Settings.ValueKind != JsonValueKind.Object || request.Settings.GetRawText().Length > MaxSettingsLength)
            return new(false, Pick("Ce modèle n’a pas pu être enregistré.", "This template could not be saved."), templates);

        var index = templates.FindIndex(t => string.Equals(t.Name, name, StringComparison.CurrentCultureIgnoreCase));
        if (index < 0 && templates.Count >= MaxCount)
            return new(false, Pick($"Vous avez déjà {MaxCount} modèles : supprimez-en un d’abord.", $"You already have {MaxCount} templates: delete one first."), templates);
        var template = new CardTemplate(name, request.Settings.Clone());
        if (index < 0) templates.Add(template);
        else templates[index] = template;

        await StoreAsync(db, setting, templates);
        return new(true, Pick($"Modèle « {name} » enregistré.", $"Template ‘{name}’ saved."), templates);
    }

    public static async Task<CardTemplateResult> DeleteAsync(AppDbContext db, string? name)
    {
        var (setting, templates) = await LoadAsync(db);
        if (templates.RemoveAll(t => t.Name == name) == 0)
            return new(false, Pick("Ce modèle n’existe plus.", "This template no longer exists."), templates);
        await StoreAsync(db, setting, templates);
        return new(true, Pick("Modèle supprimé.", "Template deleted."), templates);
    }

    private static async Task<(SiteSetting?, List<CardTemplate>)> LoadAsync(AppDbContext db)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == SettingKey);
        return (setting, Read(setting?.Value));
    }

    private static async Task StoreAsync(AppDbContext db, SiteSetting? setting, List<CardTemplate> templates)
    {
        var json = JsonSerializer.Serialize(templates, JsonSerializerOptions.Web);
        if (setting is null) db.SiteSettings.Add(new SiteSetting { Key = SettingKey, Value = json });
        else setting.Value = json;
        await db.SaveChangesAsync();
    }
}
