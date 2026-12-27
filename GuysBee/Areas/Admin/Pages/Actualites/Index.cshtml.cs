using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Actualites;

[RequestSizeLimit(GalleryService.MaxRequestBytes)]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;
    private readonly GalleryService _gallery;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner, GalleryService gallery)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
        _gallery = gallery;
    }

    public List<Post> Posts { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();
    public Dictionary<int, List<MediaAsset>> Extras { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Posts = await _db.Posts.AsNoTracking().Include(p => p.CoverMedia).OrderByDescending(p => p.PublishedUtc).ToListAsync();
        Photos = await AdminPhoto.LibraryAsync(_db);
        Extras = await _gallery.LoadAsync(GalleryOwner.Post);
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        var post = new Post
        {
            Title = "Nouvelle actualité",
            Slug = "brouillon-" + Guid.NewGuid().ToString("N")[..8],
            PublishedUtc = DateTime.UtcNow
        };
        _db.Posts.Add(post);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Brouillon créé : écrivez votre nouvelle, puis cochez « Publier ».", "Draft created: write your news, then tick ‘Publish’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? title, string? titleEn, string? summary, string? summaryEn,
        string? body, string? bodyEn, DateTime? publishedOn, bool isPublished, int? mediaId, IFormFile? photo,
        [Bind(Prefix = "gallery")] GalleryInput gallery)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = SiteText.Pick("Le titre est obligatoire.", "Enter a title.");
            return RedirectToPage();
        }
        var (newMedia, error) = await AdminPhoto.ResolveAsync(_db, _media, photo, mediaId);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToPage();
        }
        // L'adresse suit le titre tant que la nouvelle n'a jamais été publiée, puis ne change plus (liens partagés).
        if (post.Slug.StartsWith("brouillon-", StringComparison.Ordinal) && isPublished)
            post.Slug = await UniqueSlugAsync(title, post.Id);
        post.Title = title.Trim();
        post.TitleEn = NullIfWhite(titleEn);
        post.Summary = summary?.Trim() ?? "";
        post.SummaryEn = NullIfWhite(summaryEn);
        post.Body = _cleaner.Clean(body);
        post.BodyEn = string.IsNullOrWhiteSpace(bodyEn) ? null : _cleaner.Clean(bodyEn);
        // La date choisie est conservée à midi pour ne pas changer de jour selon le fuseau horaire.
        if (publishedOn is { } day && day.Date != post.PublishedUtc.ToLocalTime().Date)
            post.PublishedUtc = day.Date == DateTime.Today ? DateTime.UtcNow : DateTime.SpecifyKind(day.Date.AddHours(12), DateTimeKind.Local).ToUniversalTime();
        post.IsPublished = isPublished;
        var previousMain = post.CoverMediaId;
        post.CoverMediaId = newMedia;
        await _db.SaveChangesAsync();
        var photos = await _gallery.SaveAsync(GalleryOwner.Post, post.Id, gallery, previousMain, post.CoverMediaId);
        post.CoverMediaId = photos.MainMediaId;
        await _db.SaveChangesAsync();
        // L'aperçu avant enregistrement doit ouvrir l'adresse que la nouvelle vient de recevoir.
        HttpContext.Items[DraftRender.TargetKey] = $"/Actualites/{post.Slug}?{DraftPreview.Query}=1";
        TempData["Message"] = isPublished
            ? SiteText.Pick($"« {post.Title} » est enregistrée et publiée.", $"‘{post.Title}’ saved and published.")
            : SiteText.Pick($"« {post.Title} » est enregistrée en brouillon.", $"‘{post.Title}’ saved as a draft.");
        if (photos.Errors.Count > 0) TempData["Error"] = string.Join(" ", photos.Errors);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post is not null)
        {
            _db.Posts.Remove(post);
            await _gallery.StageRemovalAsync(GalleryOwner.Post, post.Id);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Actualité supprimée.", "News post deleted.");
        }
        return RedirectToPage();
    }

    private async Task<string> UniqueSlugAsync(string title, int id)
    {
        var root = TextTools.Slugify(title);
        if (root.Length == 0) root = "actualite";
        if (root.Length > 80) root = root[..80].TrimEnd('-');
        var slug = root;
        for (var n = 2; await _db.Posts.AnyAsync(p => p.Slug == slug && p.Id != id); n++)
            slug = $"{root}-{n}";
        return slug;
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
