using GuysBee.Data;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public record SiteLink(string Group, string Label, string Url);

/// <summary>Pages du site proposées dans les listes déroulantes du back-office.</summary>
public static class SiteLinks
{
    public static string PublicUrl(string slug) =>
        slug.Trim('/').ToLowerInvariant() switch
        {
            "fidelite" => "/Fidelite",
            "prestations" => "/Prestations",
            var contentSlug => "/" + contentSlug
        };

    public static string NormalizePublicUrl(string url)
    {
        if (!url.StartsWith("/p/", StringComparison.OrdinalIgnoreCase))
            return url;

        var suffix = url[3..];
        var separator = suffix.IndexOfAny('?', '#');
        var slug = separator < 0 ? suffix : suffix[..separator];
        var trailing = separator < 0 ? "" : suffix[separator..];
        return PublicUrl(slug) + trailing;
    }

    public static string NormalizeHtmlPublicUrls(string html) =>
        html.Replace("href=\"/p/", "href=\"/", StringComparison.OrdinalIgnoreCase)
            .Replace("href='/p/", "href='/", StringComparison.OrdinalIgnoreCase)
            .Replace("href=/p/", "href=/", StringComparison.OrdinalIgnoreCase);

    public static async Task<List<SiteLink>> LoadAsync(AppDbContext db)
    {
        var pages = SiteText.Pick("Pages du site", "Site pages");
        var links = new List<SiteLink>
        {
            new(pages, SiteText.Pick("Accueil", "Home"), "/"),
            new(pages, SiteText.Pick("Boutique (toutes les gammes)", "Shop (all ranges)"), "/Produits"),
            new(pages, SiteText.Pick("Programme de fidélité", "Loyalty programme"), "/Fidelite"),
            new(pages, SiteText.Pick("Parrainer une ruche", "Sponsor a hive"), "/Parrainage"),
            new(pages, SiteText.Pick("Animations", "Workshops"), "/Animations"),
            new(pages, SiteText.Pick("Mariages et événements", "Weddings and events"), "/Prestations"),
            new(pages, SiteText.Pick("Où nous trouver", "Where to find us"), "/OuNousTrouver"),
            new(pages, SiteText.Pick("Promotions", "Offers"), "/Promotions"),
            new(pages, SiteText.Pick("Actualités", "News"), "/Actualites"),
            new(pages, SiteText.Pick("Questions fréquentes", "FAQ"), "/Faq"),
            new(pages, SiteText.Pick("La ruche au fil des saisons", "The hive through the seasons"), "/Calendrier"),
            new(pages, SiteText.Pick("Galerie", "Gallery"), "/Galerie"),
            new(pages, "Contact", "/Contact"),
            new(pages, "Newsletter", "/Newsletter")
        };
        var ranges = SiteText.Pick("Gammes de produits", "Product ranges");
        foreach (var c in await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync())
            links.Add(new(ranges, SiteText.Pick(c.Name, c.NameEn), "/Produits?gamme=" + c.Slug));
        var content = SiteText.Pick("Pages de contenu", "Content pages");
        foreach (var p in await db.ContentPages.AsNoTracking()
                     .Where(p => p.Slug != "prestations" && p.Slug != "fidelite").OrderBy(p => p.Title).ToListAsync())
            links.Add(new(content, SiteText.Pick(p.Title, p.TitleEn), PublicUrl(p.Slug)));
        return links;
    }
}
