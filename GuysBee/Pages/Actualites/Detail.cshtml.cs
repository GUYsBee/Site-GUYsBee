using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Actualites;

public class DetailModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly GalleryService _gallery;
    public DetailModel(AppDbContext db, GalleryService gallery) { _db = db; _gallery = gallery; }

    public Post Post { get; private set; } = null!;
    public List<PhotoItem> Photos { get; private set; } = new();
    public bool IsDraft { get; private set; }

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var post = await _db.Posts.AsNoTracking().Include(p => p.CoverMedia)
            .FirstOrDefaultAsync(p => p.Slug == slug);
        if (post is null) return NotFound();
        IsDraft = !post.IsPublished || post.PublishedUtc > DateTime.UtcNow;
        if (IsDraft && !DraftPreview.Requested(HttpContext)) return NotFound();
        Post = post;
        Photos = GalleryService.Compose(post.CoverMedia, await _gallery.LoadAsync(GalleryOwner.Post, post.Id));
        return Page();
    }
}
