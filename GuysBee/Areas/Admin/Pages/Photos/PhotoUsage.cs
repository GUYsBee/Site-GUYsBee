using System.Text.RegularExpressions;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Photos;

/// <summary>État d'une photo tel que le visiteur la voit.</summary>
public enum PhotoState { Online, Draft, Hidden }

/// <summary>
/// Endroits du site public où chaque photo est affichée. Une photo « brouillon » n'est absente que de la galerie :
/// un produit, un marché ou le calendrier peuvent l'afficher. Les règles reprennent celles des pages publiques.
/// </summary>
public static partial class PhotoUsage
{
    [GeneratedRegex(@"media/([A-Za-z0-9_-]+?)-\d+\.webp")]
    private static partial Regex EmbeddedPhoto();

    public static PhotoState State(MediaAsset photo, IReadOnlyDictionary<int, List<string>> usage) =>
        usage.ContainsKey(photo.Id) ? PhotoState.Online
        : photo.Status == MediaStatus.Hidden ? PhotoState.Hidden
        : PhotoState.Draft;

    public static async Task<Dictionary<int, List<string>>> LoadAsync(AppDbContext db)
    {
        var photos = await db.MediaAssets.AsNoTracking().ToListAsync();
        var byId = photos.ToDictionary(p => p.Id);
        var byName = photos.GroupBy(p => p.BaseName).ToDictionary(g => g.Key, g => g.First().Id);
        var usage = new Dictionary<int, List<string>>();

        void Add(int? id, string place)
        {
            if (id is not int key || !byId.ContainsKey(key)) return;
            if (!usage.TryGetValue(key, out var places)) usage[key] = places = new List<string>();
            if (!places.Contains(place)) places.Add(place);
        }

        void AddName(string? name, string place)
        {
            if (!string.IsNullOrEmpty(name) && byName.TryGetValue(name, out var id)) Add(id, place);
        }

        void AddHtml(string place, params string?[] texts)
        {
            foreach (var text in texts.Where(t => !string.IsNullOrEmpty(t)))
                foreach (Match match in EmbeddedPhoto().Matches(text!)) AddName(match.Groups[1].Value, place);
        }

        var extras = (await db.GalleryPhotos.AsNoTracking().OrderBy(g => g.SortOrder).ToListAsync())
            .ToLookup(g => (g.Owner, g.OwnerId), g => g.MediaId);
        void AddExtras(GalleryOwner owner, int ownerId, string place)
        {
            foreach (var id in extras[(owner, ownerId)])
                if (byId.TryGetValue(id, out var p) && p.Status != MediaStatus.Hidden && p.Kind == MediaKind.Image) Add(id, place);
        }

        foreach (var p in photos.Where(p => p.Status == MediaStatus.Published))
        {
            Add(p.Id, SiteText.Pick("Galerie photos", "Photo gallery"));
            if (p.ShowInHero && p.Kind == MediaKind.Image) Add(p.Id, SiteText.Pick("Carrousel de l'accueil", "Homepage carousel"));
        }

        AddName(await db.SiteSettings.Where(s => s.Key == "site.logoMedia").Select(s => s.Value).FirstOrDefaultAsync(),
            SiteText.Pick("Logo du site", "Website logo"));

        var sections = await db.HomeSections.AsNoTracking().Where(s => s.IsVisible).ToListAsync();
        var home = SiteText.Pick("Page d'accueil", "Home page");
        foreach (var s in sections) AddHtml(home, s.BodyHtml, s.BodyHtmlEn);

        if (sections.Any(s => s.Kind == "Cartes"))
            foreach (var h in await db.HomeHighlights.AsNoTracking().Where(h => h.IsVisible).ToListAsync())
                if (h.MediaId is int id && byId.GetValueOrDefault(id)?.Kind == MediaKind.Image)
                    Add(id, SiteText.Pick($"Accueil : « {h.Title} »", $"Home: ‘{SiteText.Pick(h.Title, h.TitleEn)}’"));

        var pages = await db.ContentPages.AsNoTracking().Where(p => p.IsPublished).ToListAsync();
        foreach (var page in pages)
        {
            var label = SiteText.Pick($"Page « {page.Title} »", $"Page ‘{SiteText.Pick(page.Title, page.TitleEn)}’");
            Add(page.HeroMediaId, label);
            AddExtras(GalleryOwner.ContentPage, page.Id, label);
            AddHtml(label, page.BodyHtml, page.BodyHtmlEn);
        }

        if (sections.Any(s => s.Kind == "Equipe") || pages.Any(p => p.Key == "histoire"))
            foreach (var m in await db.TeamMembers.AsNoTracking().Where(m => m.IsVisible).ToListAsync())
                Add(m.MediaId, SiteText.Pick($"Équipe : {m.Name}", $"Team: {m.Name}"));

        foreach (var g in await db.LoyaltyGifts.AsNoTracking().Where(g => g.IsActive && g.MediaId != null).ToListAsync())
            Add(g.MediaId, SiteText.Pick($"Cadeau fidélité : {g.Name}", $"Loyalty gift: {SiteText.Pick(g.Name, g.NameEn)}"));

        foreach (var c in await db.HiveCalendarEntries.AsNoTracking().Where(c => c.IsVisible).ToListAsync())
            Add(c.MediaId, SiteText.Pick($"Calendrier : {c.Title}", $"Calendar: {SiteText.Pick(c.Title, c.TitleEn)}"));

        foreach (var p in await db.Products.AsNoTracking().Where(p => p.IsActive).ToListAsync())
        {
            var label = SiteText.Pick($"Produit : {p.Name}", $"Product: {SiteText.Pick(p.Name, p.NameEn)}");
            Add(p.MainMediaId, label);
            AddExtras(GalleryOwner.Product, p.Id, label);
        }

        if (pages.Any(p => p.Key == "prestations"))
            foreach (var p in await db.Prestations.AsNoTracking().Where(p => p.IsVisible).ToListAsync())
            {
                var label = SiteText.Pick($"Prestation : {p.Title}", $"Service: {SiteText.Pick(p.Title, p.TitleEn)}");
                Add(p.MediaId, label);
                AddExtras(GalleryOwner.Prestation, p.Id, label);
            }

        foreach (var w in await db.Workshops.AsNoTracking().Where(w => w.IsVisible).ToListAsync())
        {
            var label = SiteText.Pick($"Animation : {w.Name}", $"Workshop: {SiteText.Pick(w.Name, w.NameEn)}");
            Add(w.MediaId, label);
            AddExtras(GalleryOwner.Workshop, w.Id, label);
            AddHtml(label, w.Description, w.DescriptionEn);
        }

        foreach (var plan in await db.SponsorshipPlans.AsNoTracking().Where(p => p.IsVisible).ToListAsync())
        {
            var label = SiteText.Pick($"Parrainage : {plan.Name}", $"Sponsorship: {SiteText.Pick(plan.Name, plan.NameEn)}");
            Add(plan.MediaId, label);
            AddExtras(GalleryOwner.SponsorshipPlan, plan.Id, label);
            AddHtml(label, plan.Description, plan.DescriptionEn);
        }

        var now = DateTime.UtcNow;
        foreach (var post in await db.Posts.AsNoTracking().Where(p => p.IsPublished && p.PublishedUtc <= now).ToListAsync())
        {
            var label = SiteText.Pick($"Actualité : {post.Title}", $"News: {SiteText.Pick(post.Title, post.TitleEn)}");
            Add(post.CoverMediaId, label);
            AddExtras(GalleryOwner.Post, post.Id, label);
        }

        foreach (var shop in await db.SalePoints.AsNoTracking().Where(s => s.IsActive).ToListAsync())
        {
            var label = SiteText.Pick($"Lieu de revente : {shop.Name}", $"Stockist: {shop.Name}");
            AddName(shop.PhotoBaseName, label);
            AddExtras(GalleryOwner.SalePoint, shop.Id, label);
        }

        foreach (var market in await db.MarketEvents.AsNoTracking().Where(e => e.IsVisible).ToListAsync())
        {
            var label = SiteText.Pick($"Marché : {market.Title}", $"Market: {market.Title}");
            AddName(market.PhotoBaseName, label);
            AddExtras(GalleryOwner.MarketEvent, market.Id, label);
        }

        return usage;
    }
}
