using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<HomeSection> Sections { get; private set; } = new();
    public List<Product> Products { get; private set; } = new();
    public HiveCalendarEntry? CurrentMonth { get; private set; }
    public MediaAsset? HeroMedia { get; private set; }
    public List<MediaAsset> HeroMedias { get; private set; } = new();
    public List<MediaAsset> GalleryTeaser { get; private set; } = new();
    public List<TeamMember> Team { get; private set; } = new();
    public List<HomeHighlight> Highlights { get; private set; } = new();
    public List<MarketOccurrence> Markets { get; private set; } = new();
    public List<SalePoint> Shops { get; private set; } = new();
    public List<(Product Product, ProductVariant Variant)> Offers { get; private set; } = new();
    public List<Testimonial> Testimonials { get; private set; } = new();
    public List<Post> News { get; private set; } = new();
    public string FarmLocation { get; private set; } = "";
    public string? FarmPageSlug { get; private set; }
    public Dictionary<string, string> HomeTexts { get; private set; } = new();

    public async Task OnGetAsync()
    {
        HomeTexts = await _db.SiteSettings.AsNoTracking()
            .Where(s => s.Key.StartsWith(Services.HomeTexts.Prefix))
            .ToDictionaryAsync(s => s.Key, s => s.Value);
        Sections = await _db.HomeSections.AsNoTracking().Include(s => s.Media)
            .Where(s => s.IsVisible && s.Kind != "Etapes").OrderBy(s => s.SortOrder).ToListAsync();

        Products = await _db.Products.AsNoTracking().Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync();

        var month = DateTime.Now.Month;
        CurrentMonth = await _db.HiveCalendarEntries.AsNoTracking().Include(c => c.Media)
            .FirstOrDefaultAsync(c => c.Month == month && c.IsVisible);

        GalleryTeaser = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published).OrderBy(m => m.SortOrder).Take(6).ToListAsync();

        if (Sections.Any(s => s.Kind == "Equipe"))
            Team = await _db.TeamMembers.AsNoTracking().Include(m => m.Media)
                .Where(m => m.IsVisible).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();

        if (Sections.Any(s => s.Kind == "Cartes"))
            Highlights = await _db.HomeHighlights.AsNoTracking().Include(h => h.Media)
                .Where(h => h.IsVisible).OrderBy(h => h.SortOrder).ThenBy(h => h.Id).ToListAsync();

        if (Sections.Any(s => s.Kind == "Marche"))
        {
            var markets = await _db.MarketEvents.AsNoTracking().Where(e => e.IsVisible).ToListAsync();
            Markets = MarketSchedule.Upcoming(markets, DateTime.Now).Take(4).ToList();
            Shops = await _db.SalePoints.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Name).Take(3).ToListAsync();
        }

        if (Sections.Any(s => s.Kind == "Offre"))
            Offers = Products.SelectMany(p => p.Variants.Where(v => v.IsActive && v.IsOnPromo(DateTime.Now))
                .Select(v => (Product: p, Variant: v))).Take(3).ToList();

        if (Sections.Any(s => s.Kind == "Avis"))
            Testimonials = await _db.Testimonials.AsNoTracking().Include(t => t.Product)
                .Where(t => t.IsVisible && t.HasConsent).OrderBy(t => t.SortOrder).ThenByDescending(t => t.CreatedUtc).Take(3).ToListAsync();

        if (Sections.Any(s => s.Kind == "Actualites"))
            News = await _db.Posts.AsNoTracking().Include(p => p.CoverMedia)
                .Where(p => p.IsPublished && p.PublishedUtc <= DateTime.UtcNow).OrderByDescending(p => p.PublishedUtc).Take(3).ToListAsync();

        var hero = Sections.FirstOrDefault(s => s.Kind == "Hero");
        if (hero is not null)
        {
            var location = await _db.SiteSettings.AsNoTracking()
                .Where(s => s.Key == "business.city" || s.Key == "business.postalCode")
                .ToDictionaryAsync(s => s.Key, s => s.Value);
            var city = location.GetValueOrDefault("business.city");
            var postalCode = location.GetValueOrDefault("business.postalCode");
            if (!string.IsNullOrWhiteSpace(city))
                FarmLocation = string.IsNullOrWhiteSpace(postalCode) ? city : $"{city} ({postalCode})";

            FarmPageSlug = await _db.ContentPages.AsNoTracking()
                .Where(p => p.Key == "histoire" && p.IsPublished && p.Slug != "")
                .Select(p => p.Slug)
                .FirstOrDefaultAsync();
        }

        HeroMedias = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image && m.ShowInHero)
            .OrderBy(m => m.SortOrder).ToListAsync();
        if (HeroMedias.Count == 0)
        {
            var fallback = (hero?.Media is { Status: MediaStatus.Published, Kind: MediaKind.Image } photo ? photo : null)
                ?? await _db.MediaAssets.AsNoTracking()
                .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image).OrderBy(m => m.SortOrder).FirstOrDefaultAsync();
            if (fallback is not null) HeroMedias.Add(fallback);
        }
        HeroMedia = HeroMedias.FirstOrDefault();
    }
}
