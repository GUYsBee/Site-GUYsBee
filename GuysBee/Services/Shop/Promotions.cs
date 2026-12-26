using GuysBee.Data;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services.Shop;

public static class PromotionKeys
{
    public const string Title = "promo.title";
    public const string TitleEn = "promo.titleEn";
    public const string Intro = "promo.intro";
    public const string IntroEn = "promo.introEn";
}

public record PromotionPageTexts(string Title, string TitleEn, string Intro, string IntroEn)
{
    public static async Task<PromotionPageTexts> LoadAsync(AppDbContext db)
    {
        var s = await db.SiteSettings.AsNoTracking().Where(x => x.Key.StartsWith("promo."))
            .ToDictionaryAsync(x => x.Key, x => x.Value);
        string V(string key, string fallback) => s.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
        return new PromotionPageTexts(
            V(PromotionKeys.Title, "Offres du moment"),
            V(PromotionKeys.TitleEn, "Current offers"),
            V(PromotionKeys.Intro, "Des prix doux selon la saison et les récoltes, dans la limite des stocks."),
            V(PromotionKeys.IntroEn, "Seasonal prices that follow our harvests, while stocks last."));
    }
}

public static class PromotionQueries
{
    public static async Task<bool> AnyActiveAsync(AppDbContext db)
    {
        var candidates = await db.ProductVariants.AsNoTracking()
            .Where(v => v.PromoPrice != null && v.IsActive && v.Product!.IsActive).ToListAsync();
        return candidates.Any(v => v.IsOnPromo(DateTime.Now));
    }
}
