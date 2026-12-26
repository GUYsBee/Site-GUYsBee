using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Actualites;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Post> Posts { get; private set; } = new();

    public async Task OnGetAsync() => Posts = await _db.Posts.AsNoTracking().Include(p => p.CoverMedia)
        .Where(p => p.IsPublished && p.PublishedUtc <= DateTime.UtcNow)
        .OrderByDescending(p => p.PublishedUtc).Take(60).ToListAsync();
}
