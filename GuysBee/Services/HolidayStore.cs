using System.Globalization;
using System.Text.Json;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Services;

public record CustomHoliday(string Id, string Name, int Month, int Day, HolidayColors Colors,
    string Motif, string Ornament, string GiftLabel, HolidayTexts Texts)
{
    public Holiday ToHoliday()
    {
        var date = new DateOnly(2000, Month, Day);
        return new Holiday(Id, Name, Name, date.ToString("d MMMM", CultureInfo.GetCultureInfo("fr-FR")),
            date.ToString("d MMMM", CultureInfo.GetCultureInfo("en-GB")), Colors, Motif, Ornament, GiftLabel, GiftLabel,
            [Texts], [Texts], Month, Day, Custom: true);
    }
}

public record HolidayCreateRequest(string? Name, string? Date, HolidayColors? Colors,
    string? Motif, string? Ornament, string? GiftLabel, HolidayTexts? Texts);
public record HolidayVersionRequest(string? Id, JsonElement Version);
public record HolidayPublishRequest(string? Id, string? Start, string? End, string? Banner, HolidayColors? Colors);
public record HolidayResult(bool Ok, string Message, string? Id = null, SiteHoliday? Publication = null);

/// <summary>Fêtes personnelles, réglages retenus par fête et publication sur le site (réglages du site).</summary>
public static class HolidayStore
{
    public const string CustomKey = "carte.holidayCustom";
    public const string VersionsKey = "carte.holidayVersions";
    public const int MaxCustom = 15;
    private const int MaxVersionLength = 6_000;

    public static List<CustomHoliday> ReadCustom(string? json) => Read<List<CustomHoliday>>(json) ?? new();

    public static Dictionary<string, JsonElement> ReadVersions(string? json) => Read<Dictionary<string, JsonElement>>(json) ?? new();

    /// <summary>Fêtes prêtes à l'emploi et fêtes personnelles, dans l'ordre du calendrier.</summary>
    public static List<Holiday> All(string? customJson, int year) =>
        Holidays.BuiltIn.Concat(ReadCustom(customJson).Select(c => c.ToHoliday()))
            .OrderBy(h => h.DateIn(year)).ToList();

    public static async Task<List<Holiday>> AllAsync(AppDbContext db, int year) =>
        All((await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == CustomKey))?.Value, year);

    /// <summary>Couleurs et bandeau d'une fête : la version retenue sur la carte, sinon les propositions.</summary>
    public static (HolidayColors Colors, string Banner) Look(Holiday holiday, IReadOnlyDictionary<string, JsonElement> versions)
    {
        var colors = holiday.Colors;
        var banner = (IsEnglish ? holiday.TextsEn : holiday.Texts)[0].Banner;
        if (!versions.TryGetValue(holiday.Id, out var version) || version.ValueKind != JsonValueKind.Object) return (colors, banner);

        static string? Text(JsonElement parent, string name) =>
            parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        if (version.TryGetProperty("colors", out var kept))
        {
            string Color(string name, string fallback) => Text(kept, name) is { } value && Holidays.IsColor(value) ? value : fallback;
            colors = colors with { Dark = Color("dark", colors.Dark), Accent = Color("accent", colors.Accent), Paper = Color("paper", colors.Paper) };
        }
        if (version.TryGetProperty("texts", out var texts) && texts.ValueKind == JsonValueKind.Object
            && texts.TryGetProperty(IsEnglish ? "en" : "fr", out var own) && Text(own, "banner") is { } written)
            banner = written;
        return (colors, banner);
    }

    /// <summary>Ambiance montrée à l'administrateur avant de l'afficher ; rien n'est enregistré.</summary>
    public static SiteHoliday? Preview(IReadOnlyDictionary<string, string> settings, string id, string? banner)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var holiday = All(settings.GetValueOrDefault(CustomKey), today.Year).FirstOrDefault(h => h.Id == id);
        if (holiday is null) return null;
        var look = Look(holiday, ReadVersions(settings.GetValueOrDefault(VersionsKey)));
        var text = Cut(banner ?? look.Banner, 60);
        return new SiteHoliday(holiday.Id, holiday.Name, holiday.NameEn, today, today, text, text,
            look.Colors.Dark, look.Colors.Accent, look.Colors.Paper);
    }

    public static async Task<HolidayResult> CreateAsync(AppDbContext db, HolidayCreateRequest? request)
    {
        var name = request?.Name?.Trim() ?? "";
        if (name.Length == 0) return new(false, Pick("Donnez un nom à votre fête.", "Give your holiday a name."));
        if (name.Length > 30) return new(false, Pick("Ce nom est trop long.", "This name is too long."));
        if (!TryDate(request!.Date, out var date)) return new(false, Pick("Choisissez la date de votre fête.", "Pick the date of your holiday."));
        var colors = Normalize(request.Colors);
        if (colors is null) return new(false, Pick("Cette fête n’a pas pu être enregistrée.", "This holiday could not be saved."));

        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == CustomKey);
        var custom = ReadCustom(setting?.Value);
        if (custom.Count >= MaxCustom)
            return new(false, Pick($"Vous avez déjà {MaxCustom} fêtes : supprimez-en une d’abord.", $"You already have {MaxCustom} holidays: delete one first."));

        var texts = request.Texts;
        var holiday = new CustomHoliday("perso-" + Guid.NewGuid().ToString("N")[..8], name, date.Month, date.Day, colors,
            Holidays.Motifs.Contains(request.Motif) ? request.Motif! : "",
            Holidays.Ornaments.Contains(request.Ornament) ? request.Ornament! : "",
            Cut(request.GiftLabel, 20) is { Length: > 0 } gift ? gift : Pick("Idée cadeau", "Gift idea"),
            new HolidayTexts(Cut(texts?.Headline, 70), Cut(texts?.Tagline, 70), Cut(texts?.Banner, 60), Cut(texts?.Invitation, 60)));
        custom.Add(holiday);
        await WriteAsync(db, setting, CustomKey, custom);
        return new(true, Pick($"« {name} » est ajoutée à vos fêtes.", $"‘{name}’ added to your holidays."), holiday.Id);
    }

    public static async Task<HolidayResult> DeleteAsync(AppDbContext db, string? id)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == CustomKey);
        var custom = ReadCustom(setting?.Value);
        if (custom.RemoveAll(h => h.Id == id) == 0)
            return new(false, Pick("Cette fête n’existe plus.", "This holiday no longer exists."));
        await WriteAsync(db, setting, CustomKey, custom);
        await ResetVersionAsync(db, id);
        var published = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == SiteHoliday.Key);
        if (SiteHoliday.Read(published?.Value)?.Id == id) await UnpublishAsync(db);
        return new(true, Pick("Fête supprimée.", "Holiday deleted."), id);
    }

    public static async Task<HolidayResult> SaveVersionAsync(AppDbContext db, HolidayVersionRequest? request)
    {
        var id = request?.Id ?? "";
        if (request is null || request.Version.ValueKind != JsonValueKind.Object || request.Version.GetRawText().Length > MaxVersionLength
            || (await AllAsync(db, DateTime.Now.Year)).All(h => h.Id != id))
            return new(false, Pick("Vos réglages n’ont pas pu être retenus.", "Your settings could not be kept."));

        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == VersionsKey);
        var versions = ReadVersions(setting?.Value);
        versions[id] = request.Version.Clone();
        await WriteAsync(db, setting, VersionsKey, versions);
        return new(true, Pick("Vos réglages sont retenus pour la prochaine fois.", "Your settings are kept for next time."), id);
    }

    public static async Task<HolidayResult> ResetVersionAsync(AppDbContext db, string? id)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == VersionsKey);
        var versions = ReadVersions(setting?.Value);
        if (id is not null && versions.Remove(id)) await WriteAsync(db, setting, VersionsKey, versions);
        return new(true, Pick("Réglages proposés rétablis.", "Suggested settings restored."), id);
    }

    public static async Task<HolidayResult> PublishAsync(AppDbContext db, HolidayPublishRequest? request)
    {
        var holiday = (await AllAsync(db, DateTime.Now.Year)).FirstOrDefault(h => h.Id == request?.Id);
        var colors = Normalize(request?.Colors);
        if (holiday is null || colors is null)
            return new(false, Pick("Cette ambiance n’a pas pu être affichée.", "This mood could not be displayed."));
        if (!TryDate(request!.Start, out var start) || !TryDate(request.End, out var end) || end < start)
            return new(false, Pick("Vérifiez les dates : la fin doit suivre le début.", "Check the dates: the end must follow the start."));
        if (end < DateOnly.FromDateTime(DateTime.Now))
            return new(false, Pick("Cette période est déjà passée.", "This period is already over."));

        var banner = Cut(request.Banner, 60);
        var french = IsEnglish ? holiday.Texts[0].Banner : banner;
        var english = IsEnglish ? banner : holiday.TextsEn[0].Banner;
        var publication = new SiteHoliday(holiday.Id, holiday.Name, holiday.NameEn, start, end,
            banner.Length > 0 ? french : "", banner.Length > 0 ? english : "", colors.Dark, colors.Accent, colors.Paper);
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == SiteHoliday.Key);
        await WriteAsync(db, setting, SiteHoliday.Key, publication);
        return new(true, Pick("C’est enregistré : le site prendra ces couleurs pendant la période choisie.",
            "Saved: the site will use these colours during the chosen period."), holiday.Id, publication);
    }

    public static async Task<HolidayResult> UnpublishAsync(AppDbContext db)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == SiteHoliday.Key);
        if (setting is not null)
        {
            db.SiteSettings.Remove(setting);
            await db.SaveChangesAsync();
        }
        return new(true, Pick("Le site a retrouvé son apparence habituelle.", "The site is back to its usual look."));
    }

    private static HolidayColors? Normalize(HolidayColors? c)
    {
        if (c is null) return null;
        string Lower(string? v) => v?.ToLowerInvariant() ?? "";
        var colors = new HolidayColors(Lower(c.Dark), Lower(c.Accent), Lower(c.Paper), Lower(c.Card), Lower(c.Price));
        return new[] { colors.Dark, colors.Accent, colors.Paper }.All(Holidays.IsColor)
            && new[] { colors.Card, colors.Price }.All(v => v.Length == 0 || Holidays.IsColor(v)) ? colors : null;
    }

    private static bool TryDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string Cut(string? value, int length)
    {
        var text = value?.Trim() ?? "";
        return text.Length <= length ? text : text[..length];
    }

    private static T? Read<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web); }
        catch (JsonException) { return null; }
    }

    private static async Task WriteAsync<T>(AppDbContext db, SiteSetting? setting, string key, T value)
    {
        var json = JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
        if (setting is null) db.SiteSettings.Add(new SiteSetting { Key = key, Value = json });
        else setting.Value = json;
        await db.SaveChangesAsync();
    }
}
