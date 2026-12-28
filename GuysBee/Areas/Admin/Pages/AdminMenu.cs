using GuysBee.Components;
using GuysBee.Data.Entities;
using GuysBee.Services;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages;

/// <summary>Un écran de l'administration. Id désigne la fiche, pour les écrans qui en modifient une seule.</summary>
public sealed record AdminLink(string Page, string Label, int? Id = null);

public sealed record AdminSection(string Label, List<AdminLink> Links);

/// <summary>Relie les pages du site aux écrans qui permettent de les modifier.</summary>
public static class AdminMenu
{
    private static readonly string[] Paths =
        ["/", "/Produits", "/Fidelite", "/Promotions", "/Parrainage", "/Animations", "/Prestations", "/OuNousTrouver",
         "/Calendrier", "/Galerie", "/Actualites", "/Faq", "/Contact"];

    /// <summary>Écrans qui modifient cette page du site. pages : identifiant de chaque page de texte, par adresse.</summary>
    public static List<AdminLink> For(string? url, IReadOnlyDictionary<string, int> pages)
    {
        var path = (url ?? "").Split('?', '#')[0].TrimEnd('/').ToLowerInvariant();
        List<AdminLink> Text(string slug) => pages.TryGetValue(slug, out var id)
            ? [new("/Textes/Edit", Pick("Texte de la page", "Page text"), id)]
            : [];

        List<AdminLink> Content(string slug)
        {
            var links = Text(slug);
            if (slug == "histoire") links.Add(new("/Equipe/Index", Pick("Engagements et équipe", "Commitments and team")));
            return links;
        }

        if (path.StartsWith("/p/"))
            return Content(path[3..]);

        return path switch
        {
            "" when url?.StartsWith('/') == true =>
            [
                new("/Accueil/Index", Pick("Page d’accueil", "Home page")),
                new("/MisesEnAvant/Index", Pick("Cartes à la une", "Featured cards")),
                new("/Annonce/Index", Pick("Bandeaux et saisons", "Banners and seasons")),
                new("/Avis/Index", Pick("Avis clients", "Customer reviews"))
            ],
            "/produits" =>
            [
                new("/Miels/Index", Pick("Produits, prix et stocks", "Products, prices and stock")),
                new("/Boutique/Index", Pick("Boutique et livraison", "Shop and delivery"))
            ],
            "/fidelite" => LoyaltyLinks(Text("fidelite")),
            "/promotions" => [new("/Promotions/Index", Pick("Promotions", "Offers"))],
            "/parrainage" => [new("/Parrainage/Index", Pick("Parrainage de ruches", "Hive sponsorship"))],
            "/animations" => [new("/Animations/Index", Pick("Animations et inscriptions", "Workshops and bookings"))],
            "/prestations" => [new("/Prestations/Index", Pick("Prestations", "Services"))],
            "/ounoustrouver" =>
            [
                new("/OuNousTrouver/Index", Pick("Texte et plan de la page", "Page text and map")),
                new("/Marches/Index", Pick("Agenda des marchés", "Market calendar")),
                new("/Revendeurs/Index", Pick("Lieux de revente", "Stockists"))
            ],
            "/calendrier" => [new("/Calendrier/Index", Pick("Calendrier de la ruche", "Hive calendar"))],
            "/galerie" => [new("/Photos/Index", Pick("Liste et import des photos", "Photo list and import"))],
            "/actualites" => [new("/Actualites/Index", Pick("Actualités", "News"))],
            "/faq" => [new("/Faq/Index", Pick("Questions fréquentes", "Frequently asked questions"))],
            "/contact" => [new("/Reglages/Index", Pick("Coordonnées et réglages", "Contact details and settings"))],
            _ => Content(path.StartsWith('/') ? path[1..] : path)
        };

        static List<AdminLink> LoyaltyLinks(List<AdminLink> links)
        {
            links.Insert(0, new("/Fidelite/Index", Pick("Cadeaux et paliers", "Gifts and tiers")));
            return links;
        }
    }

    /// <summary>Menu calqué sur le site : mêmes titres, dans le même ordre. Chaque écran n'y figure qu'une fois.</summary>
    public static List<AdminSection> Site(IReadOnlyCollection<MenuItem> menu, IReadOnlyDictionary<string, int> pages)
    {
        var sections = new List<AdminSection>();
        var placed = new HashSet<(string, int?)>();

        List<AdminLink> Take(string? url, string? label)
        {
            var links = For(url, pages);
            if (label is not null)
            {
                // Une page qui n'a qu'un écran porte le même nom que sur le site.
                if (links.Count == 1) links[0] = links[0] with { Label = label };
                else if (links.Count == 2 && links[1].Page == "/Textes/Edit")
                {
                    links[0] = links[0] with { Label = label };
                    links[1] = links[1] with { Label = Pick($"{label} : texte", $"{label}: text") };
                }
            }
            return links.Where(link => placed.Add((link.Page, link.Id))).ToList();
        }

        void Add(string label, List<AdminLink> links)
        {
            if (links.Count > 0) sections.Add(new(label, links));
        }

        static string Name(MenuItem item) => Pick(item.Label, item.LabelEn);

        Add(Pick("Accueil", "Home"), Take("/", null));
        var visible = menu.Where(m => m.IsVisible).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();
        foreach (var entry in MenuViewComponent.BuildEntries(visible.Where(m => !m.IsFooter).ToList(), [], footer: false))
        {
            // Les sous-pages d'abord : leur nom est le plus précis.
            var links = entry.Children.SelectMany(child => Take(child.Url, Name(child))).ToList();
            links.AddRange(Take(entry.Item.Url, Name(entry.Item)));
            Add(Name(entry.Item), links);
        }
        Add(Pick("Bas de page", "Footer"), visible.Where(m => m.IsFooter).SelectMany(m => Take(m.Url, Name(m))).ToList());
        // Une page retirée du menu du site reste modifiable.
        Add(Pick("Pages hors menu", "Pages not in the menu"),
            Paths.Concat(pages.Keys.Where(slug => slug == "histoire").Select(SiteLinks.PublicUrl))
                .SelectMany(path => Take(path, null)).ToList());
        return sections;
    }
}
