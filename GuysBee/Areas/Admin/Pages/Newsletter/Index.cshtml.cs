using System.Text;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Newsletter;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public NewsletterConfig Config { get; private set; } = null!;
    public List<NewsletterSubscriber> Active { get; private set; } = new();
    public List<NewsletterSubscriber> Unsubscribed { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Config = await NewsletterConfig.LoadAsync(_db);
        var all = await _db.NewsletterSubscribers.AsNoTracking().OrderByDescending(s => s.ConsentUtc).ToListAsync();
        Active = all.Where(s => s.UnsubscribedUtc is null).ToList();
        Unsubscribed = all.Where(s => s.UnsubscribedUtc is not null).ToList();
    }

    public async Task<IActionResult> OnPostSaveAsync(bool enabled, string? title, string? titleEn, string? text, string? textEn)
    {
        var values = new Dictionary<string, string>
        {
            [NewsletterKeys.Enabled] = enabled ? "1" : "0",
            [NewsletterKeys.Title] = title?.Trim() ?? "",
            [NewsletterKeys.TitleEn] = titleEn?.Trim() ?? "",
            [NewsletterKeys.Text] = _cleaner.Clean(text),
            [NewsletterKeys.TextEn] = _cleaner.Clean(textEn)
        };
        var existing = await _db.SiteSettings.Where(s => s.Key.StartsWith("newsletter.")).ToListAsync();
        foreach (var (key, value) in values)
        {
            var setting = existing.FirstOrDefault(s => s.Key == key);
            if (setting is null) _db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
            else setting.Value = value;
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Réglages de la newsletter enregistrés.", "Newsletter settings saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var subscriber = await _db.NewsletterSubscribers.FindAsync(id);
        if (subscriber is not null)
        {
            _db.NewsletterSubscribers.Remove(subscriber);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Adresse supprimée.", "Address deleted.");
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var subscribers = await _db.NewsletterSubscribers.AsNoTracking()
            .Where(s => s.UnsubscribedUtc == null).OrderBy(s => s.Email).ToListAsync();
        var csv = new StringBuilder("email;date_accord;langue\r\n");
        foreach (var s in subscribers)
            csv.Append($"{SafeCell(s.Email)};{s.ConsentUtc.ToLocalTime():yyyy-MM-dd};{s.Language}\r\n");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(bytes, "text/csv", $"newsletter-guysbee-{DateTime.Now:yyyy-MM-dd}.csv");
    }

    // Évite qu'un tableur interprète une adresse saisie par un visiteur comme une formule.
    private static string SafeCell(string value) =>
        value.Length > 0 && "=+-@".Contains(value[0]) ? "'" + value : value;
}
