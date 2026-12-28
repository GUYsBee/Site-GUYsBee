using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Equipe;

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

    public List<TeamMember> Members { get; private set; } = new();

    public async Task OnGetAsync() => Members = await _db.TeamMembers.AsNoTracking().Include(m => m.Media)
        .OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();

    public async Task<IActionResult> OnPostAddAsync()
    {
        var next = (await _db.TeamMembers.MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
        _db.TeamMembers.Add(new TeamMember { Name = "Nouvelle personne", IsVisible = false, SortOrder = next });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Personne ajoutée, encore masquée : ajoutez son prénom et sa photo, puis cochez « Visible sur le site ».",
            "Person added but still hidden: add their name and photo, then tick ‘Show on the site’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? name, string? role, string? roleEn, string? bio, string? bioEn,
        bool isVisible, IFormFile? photo, bool removePhoto)
    {
        var member = await _db.TeamMembers.FindAsync(id);
        if (member is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = SiteText.Pick("Le prénom ou le nom est obligatoire.", "Enter a name.");
            return RedirectToPage();
        }
        member.Name = name.Trim();
        member.Role = role?.Trim() ?? "";
        member.RoleEn = NullIfWhite(roleEn);
        member.Bio = _cleaner.Clean(bio);
        member.BioEn = string.IsNullOrWhiteSpace(bioEn) ? null : _cleaner.Clean(bioEn);
        member.IsVisible = isVisible;
        if (removePhoto) member.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                member.MediaId = await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB.");
                return RedirectToPage();
            }
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Fiche de « {member.Name} » enregistrée.", $"{member.Name} saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var all = await _db.TeamMembers.OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        var index = all.FindIndex(m => m.Id == id);
        var target = index + (direction < 0 ? -1 : 1);
        if (index >= 0 && target >= 0 && target < all.Count)
            (all[index], all[target]) = (all[target], all[index]);
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var member = await _db.TeamMembers.FindAsync(id);
        if (member is not null)
        {
            _db.TeamMembers.Remove(member);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick($"« {member.Name} » supprimé(e).", $"{member.Name} deleted.");
        }
        return RedirectToPage();
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
