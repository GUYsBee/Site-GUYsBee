using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Clients;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(AppDbContext db, UserManager<IdentityUser> users, ILogger<IndexModel> logger)
    {
        _db = db;
        _users = users;
        _logger = logger;
    }

    public bool ShopEnabled { get; private set; }
    public bool AccountsEnabled { get; private set; }
    public string? Q { get; private set; }
    public List<ClientRow> Clients { get; private set; } = new();

    public record ClientRow(string UserId, string Name, string Email, string? Phone, string? City, bool Blocked);

    public async Task OnGetAsync(string? q)
    {
        Q = q?.Trim();
        var s = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value);
        ShopEnabled = ShopKeys.IsOn(s, ShopKeys.Enabled);
        AccountsEnabled = ShopKeys.IsOn(s, ShopKeys.AccountsEnabled);

        var profiles = await _db.CustomerProfiles.AsNoTracking().ToListAsync();
        var ids = profiles.Select(p => p.UserId).ToList();
        var users = await _users.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
        var now = DateTimeOffset.UtcNow;

        Clients = profiles
            .Join(users, p => p.UserId, u => u.Id, (p, u) => new ClientRow(
                u.Id,
                $"{p.FirstName} {p.LastName}".Trim(),
                u.Email ?? "",
                p.Phone,
                p.City,
                u.LockoutEnd is { } end && end > now))
            .Where(c => string.IsNullOrEmpty(Q)
                || c.Name.Contains(Q, StringComparison.OrdinalIgnoreCase)
                || c.Email.Contains(Q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.Name)
            .ToList();
    }

    public async Task<IActionResult> OnPostBlockAsync(string id, bool block)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return RedirectToPage();
        var lockoutEnabled = await _users.SetLockoutEnabledAsync(user, true);
        var lockoutEnd = lockoutEnabled.Succeeded
            ? await _users.SetLockoutEndDateAsync(user, block ? DateTimeOffset.MaxValue : null)
            : lockoutEnabled;
        var stamp = lockoutEnd.Succeeded ? await _users.UpdateSecurityStampAsync(user) : lockoutEnd;
        if (!stamp.Succeeded)
        {
            _logger.LogError("Modification du verrouillage impossible pour le compte {UserId} : {Errors}",
                id, string.Join(", ", stamp.Errors.Select(error => error.Code)));
            TempData["Error"] = SiteText.Pick(
                "Le compte n’a pas pu être bloqué ou réactivé. Réessayez.",
                "The account could not be blocked or reactivated. Try again.");
            return RedirectToPage();
        }
        TempData["Message"] = block
            ? SiteText.Pick("Compte bloqué : le client ne peut plus se connecter.", "Account blocked. The customer can no longer sign in.")
            : SiteText.Pick("Compte réactivé.", "Account reactivated.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return RedirectToPage();
        if (await _users.IsInRoleAsync(user, "Admin"))
        {
            TempData["Error"] = SiteText.Pick("Un compte administrateur ne peut pas être supprimé ici.", "Administrator accounts cannot be deleted here.");
            return RedirectToPage();
        }
        var profiles = await _db.CustomerProfiles.Where(p => p.UserId == id).ToListAsync();
        _db.CustomerProfiles.RemoveRange(profiles);
        await _db.SaveChangesAsync();
        await _users.DeleteAsync(user);
        TempData["Message"] = SiteText.Pick("Compte supprimé.", "Account deleted.");
        return RedirectToPage();
    }
}
