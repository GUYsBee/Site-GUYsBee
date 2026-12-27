using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

/// <summary>Page vitrine des prestations : introduction et photo d'en-tête (page « prestations »), cartes (table Prestations).</summary>
public class PrestationsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly GalleryService _gallery;
    public PrestationsModel(AppDbContext db, GalleryService gallery) { _db = db; _gallery = gallery; }

    public ContentPage PageData { get; private set; } = null!;
    public string IntroHtml => SiteText.Pick(PageData.BodyHtml, PageData.BodyHtmlEn);
    public List<Prestation> Cards { get; private set; } = new();
    public Dictionary<int, List<PhotoItem>> Photos { get; private set; } = new();
    public ExperienceBanner Banner { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var page = await _db.ContentPages.AsNoTracking().Include(p => p.HeroMedia)
            .FirstOrDefaultAsync(p => p.Key == "prestations" && p.IsPublished);
        if (page is null) return NotFound();
        PageData = page;
        Banner = await ExperienceBanners.LoadAsync(_db, ExperienceBanners.Prestations);
        Cards = await _db.Prestations.AsNoTracking().Include(p => p.Media)
            .Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        var extras = await _gallery.LoadAsync(GalleryOwner.Prestation);
        Photos = Cards.ToDictionary(c => c.Id, c => GalleryService.Compose(c.Media, extras.GetValueOrDefault(c.Id)));
        return Page();
    }
}
