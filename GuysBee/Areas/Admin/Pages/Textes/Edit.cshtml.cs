using System.ComponentModel.DataAnnotations;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Textes;

[RequestSizeLimit(GalleryService.MaxRequestBytes)]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    private readonly GalleryService _gallery;

    public EditModel(AppDbContext db, IHtmlCleaner cleaner, GalleryService gallery)
    {
        _db = db;
        _cleaner = cleaner;
        _gallery = gallery;
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty] public GalleryInput Gallery { get; set; } = new();
    public string Slug { get; private set; } = "";
    public string PublicUrl => SiteLinks.PublicUrl(Slug);
    public int? HeroMediaId { get; private set; }
    public List<MediaAsset> Photos { get; private set; } = new();
    public List<MediaAsset> Extras { get; private set; } = new();

    public class InputModel
    {
        public int Id { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.RequiredTitle))]
        [StringLength(150, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string Title { get; set; } = "";

        [StringLength(150, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? TitleEn { get; set; }

        [StringLength(300, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? MetaDescription { get; set; }

        [StringLength(300, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? MetaDescriptionEn { get; set; }

        public string? BodyHtml { get; set; }
        public string? BodyHtmlEn { get; set; }
        public bool IsPublished { get; set; } = true;
    }

    public static class ValidationText
    {
        public static string RequiredTitle => SiteText.Pick("Le titre français est obligatoire.", "The French title is required.");
        public static string MaxLength => SiteText.Pick("Ce champ est limité à {1} caractères.", "This field is limited to {1} characters.");
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await _db.ContentPages.Include(x => x.HeroMedia).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        if (p.Slug == "prestations") return RedirectToPage("/Prestations/Index");
        Slug = p.Slug;
        HeroMediaId = p.HeroMediaId;
        await LoadPhotosAsync(p.Id);
        Input = new InputModel
        {
            Id = p.Id,
            Title = p.Title,
            TitleEn = p.TitleEn,
            MetaDescription = p.MetaDescription,
            MetaDescriptionEn = p.MetaDescriptionEn,
            BodyHtml = p.BodyHtml,
            BodyHtmlEn = p.BodyHtmlEn,
            IsPublished = p.IsPublished
        };
        return Page();
    }

    public async Task<IActionResult> OnPostImageAsync(IFormFile? file, [FromServices] MediaService media)
    {
        if (file is not { Length: > 0 }) return BadRequest(new { error = SiteText.Pick("Aucune photo reçue.", "No photo received.") });
        try
        {
            var baseName = await media.SavePhotoAsync(file);
            return baseName is null
                ? BadRequest(new { error = SiteText.Pick("Photo illisible.", "The photo could not be read.") })
                : new JsonResult(new
                {
                    location = MediaUrls.Src(baseName, 1200),
                    srcset = MediaUrls.SrcSet(baseName),
                    alt = file.FileName
                });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? photo, int? mediaId, [FromServices] MediaService media)
    {
        var p = await _db.ContentPages.Include(x => x.HeroMedia).FirstOrDefaultAsync(x => x.Id == Input.Id);
        if (p is null) return NotFound();
        if (p.Slug == "prestations") return RedirectToPage("/Prestations/Index");
        Slug = p.Slug;
        if (!ModelState.IsValid)
        {
            HeroMediaId = mediaId;
            await LoadPhotosAsync(p.Id);
            return Page();
        }

        var (newMediaId, photoError) = await AdminPhoto.ResolveAsync(_db, media, photo, mediaId);
        if (photoError is not null)
        {
            ModelState.AddModelError(string.Empty, photoError);
            HeroMediaId = mediaId;
            await LoadPhotosAsync(p.Id);
            return Page();
        }

        var previousMain = p.HeroMediaId;
        p.Title = Input.Title.Trim();
        p.TitleEn = string.IsNullOrWhiteSpace(Input.TitleEn) ? null : Input.TitleEn.Trim();
        p.MetaDescription = Input.MetaDescription?.Trim();
        p.MetaDescriptionEn = string.IsNullOrWhiteSpace(Input.MetaDescriptionEn) ? null : Input.MetaDescriptionEn.Trim();
        p.BodyHtml = _cleaner.Clean(Input.BodyHtml);
        p.BodyHtmlEn = string.IsNullOrWhiteSpace(Input.BodyHtmlEn) ? null : _cleaner.Clean(Input.BodyHtmlEn);
        p.HeroMediaId = newMediaId;
        p.IsPublished = Input.IsPublished;
        p.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        var photos = await _gallery.SaveAsync(GalleryOwner.ContentPage, p.Id, Gallery, previousMain, p.HeroMediaId);
        p.HeroMediaId = photos.MainMediaId;
        await _db.SaveChangesAsync();

        TempData["Message"] = SiteText.Pick("Page enregistrée.", "Page saved.");
        if (photos.Errors.Count > 0) TempData["Error"] = string.Join(" ", photos.Errors);
        return RedirectToPage("Index");
    }

    private async Task LoadPhotosAsync(int pageId)
    {
        Photos = await AdminPhoto.LibraryAsync(_db);
        Extras = await _gallery.LoadAsync(GalleryOwner.ContentPage, pageId);
    }
}
