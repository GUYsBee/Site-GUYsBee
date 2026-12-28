using GuysBee.Data.Entities;

namespace GuysBee.Data;

/// <summary>Un produit appartient à sa gamme, et peut en plus être proposé dans « Idées cadeaux ».</summary>
public static class ProductRanges
{
    public static bool IsInRange(this Product product, string slug) =>
        product.Category?.Slug == slug
        || ((product.IsGiftIdea || product.IsBundle) && slug == MarketingSeeder.GiftRangeSlug);

    public static IQueryable<Product> InRange(this IQueryable<Product> products, string slug) =>
        slug == MarketingSeeder.GiftRangeSlug
            ? products.Where(p => p.IsGiftIdea || p.IsBundle || (p.Category != null && p.Category.Slug == slug))
            : products.Where(p => p.Category != null && p.Category.Slug == slug);
}
