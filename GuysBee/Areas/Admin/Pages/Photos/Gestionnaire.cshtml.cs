using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Photos;

public class GestionnaireModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;

    public GestionnaireModel(AppDbContext db, MediaService media)
    {
        _db = db;
        _media = media;
    }

    public List<MediaAsset> Items { get; private set; } = new();
    public List<MediaAsset> HeroItems { get; private set; } = new();
    public List<MediaAsset> CarouselChoices { get; private set; } = new();
    public Dictionary<int, List<string>> Usage { get; private set; } = new();
    public Dictionary<PhotoState, int> Counts { get; private set; } = new();
    public int CountAll { get; private set; }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Theme { get; set; }
    [BindProperty(SupportsGet = true)] public string? Filter { get; set; }

    public string[] Themes => IndexModel.Themes;

    /// <summary>L'ordre ne se règle que sur la liste complète, sinon les flèches semblent sans effet.</summary>
    public bool CanMove => string.IsNullOrWhiteSpace(Q) && string.IsNullOrWhiteSpace(Theme) && string.IsNullOrWhiteSpace(Filter);

    public async Task OnGetAsync()
    {
        var all = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Kind == MediaKind.Image)
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        CarouselChoices = all;
        HeroItems = all.Where(m => m.ShowInHero && m.Status == MediaStatus.Published).ToList();
        var list = string.IsNullOrWhiteSpace(Theme) ? all : all.Where(m => m.Theme == Theme).ToList();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            list = list.Where(m =>
                (m.Caption?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.CaptionEn?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.AltText?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.AltTextEn?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || m.SourceFileName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        Usage = await PhotoUsage.LoadAsync(_db);
        CountAll = list.Count;
        Counts = list.GroupBy(m => PhotoUsage.State(m, Usage)).ToDictionary(g => g.Key, g => g.Count());
        PhotoState? wanted = Filter switch
        {
            "en-ligne" => PhotoState.Online,
            "brouillon" => PhotoState.Draft,
            "masquee" => PhotoState.Hidden,
            _ => null
        };
        Items = wanted is null ? list : list.Where(m => PhotoUsage.State(m, Usage) == wanted).ToList();
    }

    private IActionResult Back() => RedirectToPage(new { Q, Theme, Filter });

    public async Task<IActionResult> OnPostUploadAsync(List<IFormFile> files, int? maxWidth)
    {
        var added = 0;
        var errors = new List<string>();
        foreach (var f in files.Where(f => f.Length > 0))
        {
            try { if (await _media.AddUploadAsync(f, maxWidth) is not null) added++; }
            catch (InvalidOperationException ex) { errors.Add($"{f.FileName}: {PhotoUi.UploadError(ex.Message)}"); }
            catch (UnreadableImageException)
            {
                errors.Add($"{f.FileName}: {PhotoUi.UnreadableImage}");
            }
        }
        if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
        TempData["Message"] = SiteText.Pick($"{added} photo(s) ajoutée(s) (en brouillon).", $"{added} {(added == 1 ? "photo" : "photos")} added as {(added == 1 ? "a draft" : "drafts")}.");
        return Back();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, MediaStatus status)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        m.Status = status;
        if (status != MediaStatus.Published) m.ShowInHero = false;
        await _db.SaveChangesAsync();
        TempData["Message"] = status switch
        {
            MediaStatus.Published => SiteText.Pick("Photo publiée sur le site.", "Photo published on the site."),
            MediaStatus.Hidden => SiteText.Pick("Photo masquée.", "Photo hidden."),
            _ => SiteText.Pick("Photo remise en brouillon.", "Photo moved back to drafts.")
        };
        return Back();
    }

    public async Task<IActionResult> OnPostCarouselAddAsync(IFormFile? photo, int? mediaId, int? cropSourceId)
    {
        var (asset, error) = await ResolveCarouselPhotoAsync(photo, mediaId);
        if (error is not null)
        {
            TempData["Error"] = error;
            return Back();
        }
        if (asset!.ShowInHero && asset.Status == MediaStatus.Published)
        {
            TempData["Error"] = SiteText.Pick("Cette photo est déjà dans le carrousel.", "This photo is already in the carousel.");
            return Back();
        }
        await CopyCropMetadataAsync(asset, cropSourceId);

        asset.ShowInHero = true;
        asset.Status = MediaStatus.Published;
        asset.SortOrder = (await _db.MediaAssets.MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo ajoutée au carrousel de l'accueil.", "Photo added to the homepage carousel.");
        return Back();
    }

    public async Task<IActionResult> OnPostCarouselReplaceAsync(int id, IFormFile? photo, int? mediaId, int? cropSourceId)
    {
        var current = await _db.MediaAssets.FindAsync(id);
        if (current is not { ShowInHero: true, Status: MediaStatus.Published, Kind: MediaKind.Image }) return NotFound();

        var (replacement, error) = await ResolveCarouselPhotoAsync(photo, mediaId);
        if (error is not null)
        {
            TempData["Error"] = error;
            return Back();
        }
        if (replacement!.Id == current.Id)
        {
            TempData["Message"] = SiteText.Pick("La photo du carrousel est inchangée.", "The carousel photo is unchanged.");
            return Back();
        }
        if (replacement.ShowInHero && replacement.Status == MediaStatus.Published)
        {
            TempData["Error"] = SiteText.Pick("Cette photo est déjà dans une autre position du carrousel.", "This photo is already in another carousel position.");
            return Back();
        }
        await CopyCropMetadataAsync(replacement, cropSourceId);

        var sortOrder = current.SortOrder;
        var replacementSortOrder = replacement.SortOrder;
        current.ShowInHero = false;
        current.SortOrder = replacementSortOrder;
        replacement.ShowInHero = true;
        replacement.Status = MediaStatus.Published;
        replacement.SortOrder = sortOrder;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo du carrousel remplacée.", "Carousel photo replaced.");
        return Back();
    }

    public async Task<IActionResult> OnPostCarouselMoveAsync(int id, int direction)
    {
        var slides = await _db.MediaAssets
            .Where(m => m.ShowInHero && m.Status == MediaStatus.Published && m.Kind == MediaKind.Image)
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        var index = slides.FindIndex(m => m.Id == id);
        var target = index + (direction < 0 ? -1 : 1);
        if (index >= 0 && target >= 0 && target < slides.Count)
        {
            (slides[index].SortOrder, slides[target].SortOrder) = (slides[target].SortOrder, slides[index].SortOrder);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Ordre du carrousel mis à jour.", "Carousel order updated.");
        }
        return Back();
    }

    public async Task<IActionResult> OnPostCarouselRemoveAsync(int id)
    {
        var asset = await _db.MediaAssets.FindAsync(id);
        if (asset is null) return NotFound();
        asset.ShowInHero = false;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo retirée du carrousel.", "Photo removed from the carousel.");
        return Back();
    }

    private async Task<(MediaAsset? Asset, string? Error)> ResolveCarouselPhotoAsync(IFormFile? photo, int? mediaId)
    {
        var (resolvedId, error) = await AdminPhoto.ResolveAsync(_db, _media, photo, mediaId);
        if (error is not null) return (null, error);
        if (resolvedId is null)
            return (null, SiteText.Pick("Choisissez une photo ou envoyez-en une nouvelle.", "Choose a photo or upload a new one."));
        var asset = await _db.MediaAssets.FindAsync(resolvedId.Value);
        return asset is not { Kind: MediaKind.Image }
            ? (null, SiteText.Pick("Le fichier choisi n'est pas une photo.", "The selected file is not a photo."))
            : (asset, null);
    }

    private async Task CopyCropMetadataAsync(MediaAsset target, int? sourceId)
    {
        if (sourceId is not int id || id == target.Id) return;
        var source = await _db.MediaAssets.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id && m.Kind == MediaKind.Image);
        if (source is null) return;

        target.Caption = source.Caption;
        target.CaptionEn = source.CaptionEn;
        target.AltText = source.AltText;
        target.AltTextEn = source.AltTextEn;
        target.Theme = source.Theme;
        target.Season = source.Season;
        target.TakenOn = source.TakenOn;
    }

    public async Task<IActionResult> OnPostHeroAsync(int id)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        if (m.ShowInHero)
        {
            m.ShowInHero = false;
            TempData["Message"] = SiteText.Pick("Photo retirée du carrousel.", "Photo removed from the carousel.");
        }
        else
        {
            m.ShowInHero = true;
            m.Status = MediaStatus.Published;
            TempData["Message"] = SiteText.Pick("Photo ajoutée au carrousel de l'accueil.", "Photo added to the homepage carousel.");
        }
        await _db.SaveChangesAsync();
        return Back();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? caption, string? alt, string? photoTheme, string? photoSeason, string? captionEn = null, string? altEn = null)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        m.Caption = caption?.Trim();
        m.AltText = alt?.Trim();
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            if (form.ContainsKey(nameof(captionEn))) m.CaptionEn = captionEn?.Trim();
            if (form.ContainsKey(nameof(altEn))) m.AltTextEn = altEn?.Trim();
        }
        m.Theme = photoTheme;
        m.Season = photoSeason;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo enregistrée.", "Photo saved.");
        return Back();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var all = await _db.MediaAssets.OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i;
        var idx = all.FindIndex(m => m.Id == id);
        var target = idx + (direction < 0 ? -1 : 1);
        if (idx >= 0 && target >= 0 && target < all.Count)
            (all[idx].SortOrder, all[target].SortOrder) = (all[target].SortOrder, all[idx].SortOrder);
        await _db.SaveChangesAsync();
        return Back();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await _media.DeleteAsync(id);
        TempData["Message"] = SiteText.Pick("Photo supprimée.", "Photo deleted.");
        return Back();
    }
}
