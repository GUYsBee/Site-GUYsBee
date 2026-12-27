using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.Theme;

/// <summary>Habille le site public aux couleurs d'une fête pendant une période choisie.</summary>
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<(Holiday Holiday, DateOnly Date, int Days)> Upcoming { get; private set; } = new();
    public Dictionary<string, HolidayColors> Colors { get; private set; } = new();
    public (Holiday Holiday, DateOnly Date, int Days) Selected { get; private set; }
    /// <summary>Thème « Classique » choisi : l'apparence habituelle du site, sans fête.</summary>
    public bool IsClassic { get; private set; }
    public const string Classic = "classique";
    public SiteHoliday? Publication { get; private set; }
    public DateOnly Today { get; private set; }
    public DateOnly Start { get; private set; }
    public DateOnly End { get; private set; }
    public string Banner { get; private set; } = "";
    public bool ManualAnnouncement { get; private set; }
    public string CurrentButtonColor { get; private set; } = ButtonColor.Default;

    public async Task OnGetAsync(string? fete = null)
    {
        var settings = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        CurrentButtonColor = ButtonColor.Read(settings.GetValueOrDefault(ButtonColor.Key));
        Today = DateOnly.FromDateTime(DateTime.Now);
        var holidays = HolidayStore.All(settings.GetValueOrDefault(HolidayStore.CustomKey), Today.Year);
        var versions = HolidayStore.ReadVersions(settings.GetValueOrDefault(HolidayStore.VersionsKey));
        Upcoming = Holidays.Upcoming(holidays, Today);
        Colors = holidays.ToDictionary(h => h.Id, h => HolidayStore.Look(h, versions).Colors);
        Publication = SiteHoliday.Read(settings.GetValueOrDefault(SiteHoliday.Key)) is { } site && site.End >= Today ? site : null;
        ManualAnnouncement = AnnouncementResolver.Resolve(settings, "/", DateTime.Now) is not null;

        var wanted = fete ?? Publication?.Id;
        IsClassic = Upcoming.All(u => u.Holiday.Id != wanted);
        if (IsClassic) return;
        Selected = Upcoming.First(u => u.Holiday.Id == wanted);

        if (Publication?.Id == Selected.Holiday.Id)
        {
            (Start, End) = (Publication.Start, Publication.End);
            Banner = Pick(Publication.Banner, Publication.BannerEn);
        }
        else
        {
            // Proposé : les deux semaines avant la fête, jusqu'au lendemain.
            var from = Selected.Date.AddDays(-14);
            (Start, End) = (from > Today ? from : Today, Selected.Date.AddDays(1));
            Banner = HolidayStore.Look(Selected.Holiday, versions).Banner;
        }
    }

    public async Task<IActionResult> OnPostPublishAsync(string? id, string? start, string? end, string? banner)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var holiday = (await HolidayStore.AllAsync(_db, today.Year)).FirstOrDefault(h => h.Id == id);
        if (holiday is null)
        {
            TempData["Error"] = Pick("Choisissez une fête.", "Pick a holiday.");
            return RedirectToPage();
        }
        var versions = HolidayStore.ReadVersions(
            (await _db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == HolidayStore.VersionsKey))?.Value);
        var result = await HolidayStore.PublishAsync(_db,
            new HolidayPublishRequest(id, start, end, banner, HolidayStore.Look(holiday, versions).Colors));
        TempData[result.Ok ? "Message" : "Error"] = result.Message;
        return RedirectToPage(new { fete = id });
    }

    public async Task<IActionResult> OnPostButtonColorAsync(string? color, string? custom)
    {
        var value = (color == "custom" ? custom : color)?.ToLowerInvariant();
        if (!Holidays.IsColor(value))
        {
            TempData["Error"] = Pick("Choisissez une couleur.", "Pick a colour.");
            return RedirectToPage();
        }
        var setting = await _db.SiteSettings.FirstOrDefaultAsync(s => s.Key == ButtonColor.Key);
        if (setting is null) _db.SiteSettings.Add(new SiteSetting { Key = ButtonColor.Key, Value = value! });
        else setting.Value = value!;
        await _db.SaveChangesAsync();
        TempData["Message"] = Pick("La nouvelle couleur des boutons est en ligne.", "The new button colour is now live.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync()
    {
        TempData["Message"] = (await HolidayStore.UnpublishAsync(_db)).Message;
        return RedirectToPage(new { fete = Classic });
    }
}
