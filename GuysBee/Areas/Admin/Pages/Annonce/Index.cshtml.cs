using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Annonce;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public Dictionary<string, string> Values { get; private set; } = new();
    public List<SeasonalMessage> Seasons { get; private set; } = new();
    public List<SiteLink> Links { get; private set; } = new();

    public string V(string key) => Values.TryGetValue(key, out var v) ? v : "";

    public async Task OnGetAsync()
    {
        Values = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        Seasons = (await _db.SeasonalMessages.AsNoTracking().ToListAsync())
            .OrderBy(m => m.StartMonth).ThenBy(m => m.StartDay).ThenBy(m => m.Id).ToList();
        Links = await SiteLinks.LoadAsync(_db);
    }

    public async Task<IActionResult> OnPostSaveSeasonAsync(int? id, string? title, string? message, string? titleEn, string? messageEn,
        string? linkUrl, string? linkLabel, string? linkLabelEn, int startDay, int startMonth, int endDay, int endMonth, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            TempData["Error"] = SiteText.Pick("Écrivez le message du bandeau.", "Write the banner message.");
            return RedirectToPage();
        }
        static bool Valid(int day, int month) => month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(2028, month);
        if (!Valid(startDay, startMonth) || !Valid(endDay, endMonth))
        {
            TempData["Error"] = SiteText.Pick("Une date n'existe pas (ex. 31 avril).", "One date does not exist (e.g. 31 April).");
            return RedirectToPage();
        }
        if (!string.IsNullOrWhiteSpace(linkUrl) && !TextTools.IsSafeUrl(linkUrl))
        {
            TempData["Error"] = SiteText.Pick("Le lien doit commencer par / ou https://.", "The link must start with / or https://.");
            return RedirectToPage();
        }
        var season = id is null ? null : await _db.SeasonalMessages.FindAsync(id);
        if (id is not null && season is null) return NotFound();
        if (season is null)
        {
            season = new SeasonalMessage();
            _db.SeasonalMessages.Add(season);
        }
        season.Title = title?.Trim() ?? "";
        season.TitleEn = NullIfWhite(titleEn);
        season.Message = message.Trim();
        season.MessageEn = NullIfWhite(messageEn);
        season.LinkUrl = string.IsNullOrWhiteSpace(linkUrl) ? null : TextTools.LocalPath(linkUrl);
        season.LinkLabel = NullIfWhite(linkLabel);
        season.LinkLabelEn = NullIfWhite(linkLabelEn);
        (season.StartDay, season.StartMonth, season.EndDay, season.EndMonth) = (startDay, startMonth, endDay, endMonth);
        season.IsActive = isActive;
        await _db.SaveChangesAsync();
        HttpContext.Items[DraftRender.SeasonKey] = season;
        TempData["Message"] = SiteText.Pick("Bandeau de saison enregistré.", "Seasonal banner saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSeasonAsync(int id)
    {
        var season = await _db.SeasonalMessages.FindAsync(id);
        if (season is not null)
        {
            _db.SeasonalMessages.Remove(season);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Bandeau de saison supprimé.", "Seasonal banner deleted.");
        }
        return RedirectToPage();
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<IActionResult> OnPostAsync(Dictionary<string, string> values, bool enabled, bool closable, bool resetCookie)
    {
        string G(string k) => values.TryGetValue(k, out var v) ? v?.Trim() ?? "" : "";
        var message = _cleaner.Clean(G(AnnouncementKeys.Message));
        values[AnnouncementKeys.Message] = string.IsNullOrWhiteSpace(RichText.PlainText(message)) ? "" : message;

        var link = G(AnnouncementKeys.LinkUrl);
        if (link.Length > 0) link = values[AnnouncementKeys.LinkUrl] = TextTools.LocalPath(link);
        if (link.Length > 0 && !link.StartsWith("/") && !link.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = SiteText.Pick("Le lien doit commencer par / (page du site) ou https://.", "The link must start with / (a page on the site) or https://.");
            return RedirectToPage();
        }
        if (link.StartsWith("//"))
        {
            TempData["Error"] = SiteText.Pick("Le lien doit commencer par / (page du site) ou https://.", "The link must start with / (a page on the site) or https://.");
            return RedirectToPage();
        }
        foreach (var key in new[] { AnnouncementKeys.Start, AnnouncementKeys.End })
        {
            if (G(key).Length > 0 && !AnnouncementResolver.TryDate(G(key), out _))
            {
                TempData["Error"] = SiteText.Pick("Une date n'est pas valide.", "One of the dates is invalid.");
                return RedirectToPage();
            }
        }
        if (AnnouncementResolver.TryDate(G(AnnouncementKeys.Start), out var s0)
            && AnnouncementResolver.TryDate(G(AnnouncementKeys.End), out var e0) && e0 < s0)
        {
            TempData["Error"] = SiteText.Pick("La date de fin doit être après la date de début.", "The end date must be after the start date.");
            return RedirectToPage();
        }

        var existing = await _db.SiteSettings.ToDictionaryAsync(s => s.Key);
        string Old(string k) => existing.TryGetValue(k, out var s) ? s.Value : "";

        var contentChanged = G(AnnouncementKeys.Message) != Old(AnnouncementKeys.Message)
            || G(AnnouncementKeys.Title) != Old(AnnouncementKeys.Title);
        var version = Old(AnnouncementKeys.Version);
        if (resetCookie || contentChanged || string.IsNullOrEmpty(version))
            version = DateTime.UtcNow.Ticks.ToString();

        var final = new Dictionary<string, string>
        {
            [AnnouncementKeys.Enabled] = enabled ? "1" : "0",
            [AnnouncementKeys.Closable] = closable ? "1" : "0",
            [AnnouncementKeys.Version] = version,
        };
        foreach (var key in AnnouncementKeys.All)
            if (!final.ContainsKey(key)) final[key] = G(key);

        foreach (var (key, value) in final)
        {
            if (existing.TryGetValue(key, out var setting)) setting.Value = value;
            else _db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Annonce enregistrée.", "Announcement saved.");
        return RedirectToPage();
    }
}
