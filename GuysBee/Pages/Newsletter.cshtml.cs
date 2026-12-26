using System.ComponentModel.DataAnnotations;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class NewsletterModel : PageModel
{
    private readonly AppDbContext _db;
    public NewsletterModel(AppDbContext db) => _db = db;

    public NewsletterConfig Config { get; private set; } = null!;
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public async Task OnGetAsync() => Config = await NewsletterConfig.LoadAsync(_db);

    public async Task<IActionResult> OnPostSubscribeAsync(string? email, bool consent, string? website)
    {
        Config = await NewsletterConfig.LoadAsync(_db);
        if (!Config.Enabled) return NotFound();

        var thanks = SiteText.Pick("Merci, votre inscription est bien enregistrée.", "Thank you, you are now subscribed.");
        // Anti-spam : un robot remplit le champ caché.
        if (!string.IsNullOrEmpty(website))
        {
            Message = thanks;
            return Page();
        }

        var address = Normalize(email);
        if (address is null || !consent)
        {
            Error = SiteText.Pick("Indiquez une adresse e-mail valide et cochez la case d'accord.", "Enter a valid email address and tick the consent box.");
            return Page();
        }

        var subscriber = await _db.NewsletterSubscribers.FirstOrDefaultAsync(s => s.Email == address);
        if (subscriber is null)
        {
            _db.NewsletterSubscribers.Add(new NewsletterSubscriber { Email = address, Language = SiteText.IsEnglish ? "en" : "fr" });
        }
        else if (subscriber.UnsubscribedUtc is not null)
        {
            subscriber.UnsubscribedUtc = null;
            subscriber.ConsentUtc = DateTime.UtcNow;
            subscriber.Language = SiteText.IsEnglish ? "en" : "fr";
        }
        await _db.SaveChangesAsync();
        Message = thanks;
        return Page();
    }

    public async Task<IActionResult> OnPostUnsubscribeAsync(string? email)
    {
        Config = await NewsletterConfig.LoadAsync(_db);
        var address = Normalize(email);
        if (address is null)
        {
            Error = SiteText.Pick("Indiquez une adresse e-mail valide.", "Enter a valid email address.");
            return Page();
        }
        var subscriber = await _db.NewsletterSubscribers.FirstOrDefaultAsync(s => s.Email == address);
        if (subscriber is { UnsubscribedUtc: null })
        {
            subscriber.UnsubscribedUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        // Réponse identique, que l'adresse soit connue ou non.
        Message = SiteText.Pick("C'est noté : cette adresse ne recevra plus la lettre.", "Done: this address will no longer receive the newsletter.");
        return Page();
    }

    private static string? Normalize(string? email)
    {
        var value = email?.Trim().ToLowerInvariant();
        return !string.IsNullOrEmpty(value) && value.Length <= 200 && new EmailAddressAttribute().IsValid(value)
            && !value.Any(c => char.IsWhiteSpace(c) || c is ';' or ',' or '"' or '<' or '>')
            ? value : null;
    }
}
