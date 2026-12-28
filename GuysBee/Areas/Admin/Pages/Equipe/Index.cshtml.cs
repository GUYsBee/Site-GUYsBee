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
    public List<FarmValue> Values { get; private set; } = new();
    public static readonly IReadOnlyDictionary<string, string> ValueIcons = new Dictionary<string, string>
    {
        ["quality"] = "Médaille",
        ["fingerprint"] = "Empreinte digitale",
        ["handshake"] = "Engagement",
        ["sprout"] = "Nature",
        ["bee"] = "Abeille",
        ["leaf"] = "Feuille",
        ["pin"] = "Localisation",
        ["flower"] = "Fleur"
    };

    public async Task OnGetAsync()
    {
        Values = await _db.FarmValues.AsNoTracking().OrderBy(v => v.SortOrder).ThenBy(v => v.Id).ToListAsync();
        Members = await _db.TeamMembers.AsNoTracking().Include(m => m.Media)
            .OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        var next = (await _db.TeamMembers.MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
        _db.TeamMembers.Add(new TeamMember { Name = "Nouvelle personne", IsVisible = false, SortOrder = next });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Personne ajoutée, encore masquée : ajoutez son prénom et sa photo, puis cochez « Visible sur le site ».",
            "Person added but still hidden: add their name and photo, then tick ‘Show on the site’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddValueAsync()
    {
        var order = (await _db.FarmValues.MaxAsync(v => (int?)v.SortOrder) ?? 0) + 1;
        _db.FarmValues.Add(new FarmValue
        {
            Title = "Nouvel engagement",
            Text = "",
            Icon = "quality",
            IsVisible = false,
            SortOrder = order
        });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Carte ajoutée, encore masquée : complétez-la puis cochez « Visible sur le site ».",
            "Card added but still hidden: fill it in, then tick ‘Show on the site’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveValueAsync(int id, string? title, string? titleEn,
        string? text, string? textEn, string? icon, bool isVisible)
    {
        var value = await _db.FarmValues.FindAsync(id);
        if (value is null) return NotFound();
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = SiteText.Pick("Indiquez un titre pour la carte.", "Enter a title for the card.");
            return RedirectToPage();
        }

        value.Title = title.Trim();
        value.TitleEn = NullIfWhite(titleEn);
        value.Text = _cleaner.Clean(text);
        value.TextEn = string.IsNullOrWhiteSpace(textEn) ? null : _cleaner.Clean(textEn);
        value.Icon = ValueIcons.ContainsKey(icon ?? "") ? icon! : "quality";
        value.IsVisible = isVisible;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Carte « {value.Title} » enregistrée.", $"‘{value.Title}’ card saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveValueAsync(int id, int direction)
    {
        var all = await _db.FarmValues.OrderBy(v => v.SortOrder).ThenBy(v => v.Id).ToListAsync();
        var index = all.FindIndex(v => v.Id == id);
        var target = index + Math.Sign(direction);
        if (index >= 0 && target >= 0 && target < all.Count)
            (all[index], all[target]) = (all[target], all[index]);
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteValueAsync(int id)
    {
        var value = await _db.FarmValues.FindAsync(id);
        if (value is not null)
        {
            _db.FarmValues.Remove(value);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Carte supprimée.", "Card deleted.");
        }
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
