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
    public static NewsletterConfig From(IReadOnlyDictionary<string, string> s, bool includeMarketingIdea = false,
        MarketingIdeaContent? preview = null)
    {
        string V(string key, string fallback) => s.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
        var config = new NewsletterConfig(
            V(NewsletterKeys.Enabled, "1") != "0",
            V(NewsletterKeys.Title, "La lettre de la ruche"),
            V(NewsletterKeys.TitleEn, "News from the hive"),
            V(NewsletterKeys.Text, "Récoltes, animations et offres de saison : recevez des nouvelles du rucher."),
            V(NewsletterKeys.TextEn, "Harvests, activities and seasonal offers: get news from the apiary."));
        if (!includeMarketingIdea || !config.Enabled) return config;

        var idea = preview ?? MarketingIdeas.Read(s.GetValueOrDefault(MarketingIdeas.Key(MarketingIdea.Newsletter)));
        if (!idea.Enabled) return config;
        var definition = MarketingIdeas.All.Single(d => d.Idea == MarketingIdea.Newsletter);
        return config with
        {
            Title = idea.Title ?? definition.Title,
            TitleEn = idea.TitleEn ?? idea.Title ?? definition.TitleEn,
            Text = idea.Body ?? "Les nouvelles des récoltes, nos prochains marchés et une idée pour savourer votre miel.",
            TextEn = idea.BodyEn ?? idea.Body ?? "Harvest news, upcoming markets and an idea for enjoying your honey."
        };
    }

    public static async Task<NewsletterConfig> LoadAsync(AppDbContext db, bool includeMarketingIdea = false,
        MarketingIdeaContent? preview = null)
    {
        var ideaKey = MarketingIdeas.Key(MarketingIdea.Newsletter);
        return From(await db.SiteSettings.AsNoTracking()
            .Where(x => x.Key.StartsWith("newsletter.") || (includeMarketingIdea && x.Key == ideaKey))
            .ToDictionaryAsync(x => x.Key, x => x.Value), includeMarketingIdea, preview);
    }
}
