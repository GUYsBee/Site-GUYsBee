using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

/// <summary>Affiche une page éditable depuis l'admin (histoire, CGV, mentions...).</summary>
public class ContenuModel : PageModel
{
    private readonly AppDbContext _db;
    public ContenuModel(AppDbContext db) => _db = db;

    public ContentPage PageData { get; private set; } = null!;
    public List<TeamMember> Team { get; private set; } = new();
    public List<FarmValue> FarmValues { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        if (string.Equals(slug, "prestations", StringComparison.OrdinalIgnoreCase))
            return RedirectToPagePermanent("/Prestations");
        if (string.Equals(slug, "fidelite", StringComparison.OrdinalIgnoreCase))
            return RedirectToPagePermanent("/Fidelite");
        var page = await _db.ContentPages.AsNoTracking()
            .Include(p => p.HeroMedia)
            .FirstOrDefaultAsync(p => p.Slug == slug);
        if (page is null || (!page.IsPublished && !DraftPreview.Requested(HttpContext))) return NotFound();
        PageData = page;
        if (page.Key == "histoire")
        {
            FarmValues = await _db.FarmValues.AsNoTracking()
                .Where(v => v.IsVisible).OrderBy(v => v.SortOrder).ThenBy(v => v.Id).ToListAsync();
            Team = await _db.TeamMembers.AsNoTracking().Include(m => m.Media)
                .Where(m => m.IsVisible).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        }
        return Page();
    }
}
