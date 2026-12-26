using GuysBee.Data;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public static class NewsletterKeys
{
    public const string Enabled = "newsletter.enabled";
    public const string Title = "newsletter.title";
    public const string TitleEn = "newsletter.titleEn";
    public const string Text = "newsletter.text";
    public const string TextEn = "newsletter.textEn";
}

public record NewsletterConfig(bool Enabled, string Title, string TitleEn, string Text, string TextEn)
{
    public static NewsletterConfig From(IReadOnlyDictionary<string, string> s)
    {
        string V(string key, string fallback) => s.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
        return new NewsletterConfig(
            V(NewsletterKeys.Enabled, "1") != "0",
            V(NewsletterKeys.Title, "La lettre de la ruche"),
            V(NewsletterKeys.TitleEn, "News from the hive"),
            V(NewsletterKeys.Text, "Récoltes, animations et offres de saison : recevez des nouvelles du rucher."),
            V(NewsletterKeys.TextEn, "Harvests, activities and seasonal offers: get news from the apiary."));
    }

    public static async Task<NewsletterConfig> LoadAsync(AppDbContext db) =>
        From(await db.SiteSettings.AsNoTracking().Where(x => x.Key.StartsWith("newsletter."))
            .ToDictionaryAsync(x => x.Key, x => x.Value));
}
