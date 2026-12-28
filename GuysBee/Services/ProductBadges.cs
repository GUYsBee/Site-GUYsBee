using GuysBee.Data.Entities;

namespace GuysBee.Services;

public record BadgeView(string Css, string Label);

public static class ProductBadges
{
    /// <summary>En dessous de ce nombre de pots (toutes tailles confondues), « Derniers pots » s'affiche en automatique.</summary>
    public const int LowStock = 5;

    public static BadgeView? For(Product product)
    {
        var kind = product.Badge;
        if (kind == ProductBadge.Auto)
        {
            var stock = product.Variants.Where(v => v.IsActive).Sum(v => Math.Max(0, v.Stock));
            kind = stock is > 0 and <= LowStock ? ProductBadge.LastJars : ProductBadge.None;
        }
        return kind switch
        {
            ProductBadge.NewHarvest => new("gb-badge-new", SiteText.Pick("Nouvelle récolte", "New harvest")),
            ProductBadge.Favorite => new("gb-badge-favorite", SiteText.Pick("Coup de cœur", "Our favourite")),
            ProductBadge.LastJars => new("gb-badge-last", product.IsBundle
                ? SiteText.Pick("Derniers coffrets", "Last boxes")
                : SiteText.Pick("Derniers pots", "Last jars")),
            _ => null
        };
    }
}
