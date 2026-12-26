using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Actualites;

public class DetailModel : PageModel
{
    private readonly AppDbContext _db;
    public DetailModel(AppDbContext db) => _db = db;

    public Post Post { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var post = await _db.Posts.AsNoTracking().Include(p => p.CoverMedia)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsPublished && p.PublishedUtc <= DateTime.UtcNow);
        if (post is null) return NotFound();
        Post = post;
        return Page();
    }
}
