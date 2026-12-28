using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.MisesEnAvant;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
    }

    public List<HomeHighlight> Cards { get; private set; } = new();
    public List<SiteLink> Links { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();
    public bool BlockVisible { get; private set; }

    public async Task OnGetAsync()
    {
        Cards = await _db.HomeHighlights.AsNoTracking().Include(c => c.Media).OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        Links = await SiteLinks.LoadAsync(_db);
        Photos = await AdminPhoto.LibraryAsync(_db);
        BlockVisible = await _db.HomeSections.AnyAsync(s => s.Kind == "Cartes" && s.IsVisible);
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        var order = (await _db.HomeHighlights.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
        _db.HomeHighlights.Add(new HomeHighlight
        {
            Title = "Nouvelle carte", ButtonLabel = "En savoir plus", ButtonLabelEn = "Find out more",
            Url = "/Produits", IsVisible = false, SortOrder = order
        });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Carte ajoutée, encore masquée : complétez-la puis cochez « Visible ».", "Card added but still hidden: fill it in, then tick ‘Visible’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? title, string? titleEn, string? text, string? textEn,
        string? buttonLabel, string? buttonLabelEn, string? url, bool isVisible, int? mediaId, IFormFile? photo)
    {
        var card = await _db.HomeHighlights.FindAsync(id);
        if (card is null) return NotFound();
        if (string.IsNullOrWhiteSpace(title) || !TextTools.IsSafeUrl(url))
        {
            TempData["Error"] = SiteText.Pick("Indiquez au moins un titre et la page à ouvrir.", "Enter at least a title and the page to open.");
            return RedirectToPage();
        }
        var (newMedia, error) = await AdminPhoto.ResolveAsync(_db, _media, photo, mediaId);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToPage();
        }
        card.Title = title.Trim();
        card.TitleEn = NullIfWhite(titleEn);
        card.Text = _cleaner.Clean(text);
        card.TextEn = string.IsNullOrWhiteSpace(textEn) ? null : _cleaner.Clean(textEn);
        card.ButtonLabel = string.IsNullOrWhiteSpace(buttonLabel) ? "En savoir plus" : buttonLabel.Trim();
        card.ButtonLabelEn = NullIfWhite(buttonLabelEn);
        card.Url = TextTools.LocalPath(url!);
        card.IsVisible = isVisible;
        card.MediaId = newMedia;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Carte « {card.Title} » enregistrée.", $"‘{card.Title}’ card saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var all = await _db.HomeHighlights.OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        var i = all.FindIndex(c => c.Id == id);
        var j = i + Math.Sign(direction);
        if (i >= 0 && j >= 0 && j < all.Count) (all[i], all[j]) = (all[j], all[i]);
        for (var k = 0; k < all.Count; k++) all[k].SortOrder = k + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var card = await _db.HomeHighlights.FindAsync(id);
        if (card is not null)
        {
            _db.HomeHighlights.Remove(card);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Carte supprimée.", "Card deleted.");
        }
        return RedirectToPage();
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
