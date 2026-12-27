using System.ComponentModel.DataAnnotations;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class ContactModel : PageModel
{
    private readonly AppDbContext _db;
    public ContactModel(AppDbContext db) => _db = db;

    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty] public string? Website { get; set; }
    public bool Sent { get; private set; }
    public bool PetitsPots { get; private set; }
    public string Email { get; private set; } = "contact@guysbee.com";
    public string Address { get; private set; } = "69690 Saint-Julien-sur-Bibost";

    public class InputModel
    {
        [Required(ErrorMessage = "Merci d'indiquer votre nom."), StringLength(100)]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Merci d'indiquer votre e-mail."), EmailAddress(ErrorMessage = "Adresse e-mail invalide."), StringLength(200)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Merci d'indiquer un sujet."), StringLength(150)]
        public string Subject { get; set; } = "";

        [Required(ErrorMessage = "Merci d'écrire votre message."), StringLength(4000)]
        public string Body { get; set; } = "";
    }

    public async Task OnGetAsync(string? subject, bool petitsPots)
    {
        await LoadAsync();
        PetitsPots = petitsPots;
        if (PetitsPots)
            Input.Subject = SiteText.Pick("Devis pour des petits pots personnalisés", "Quote for personalised honey jars");
        else if (!string.IsNullOrWhiteSpace(subject))
            Input.Subject = subject.Trim();
    }

    private async Task LoadAsync()
    {
        var s = await _db.SiteSettings.AsNoTracking().Where(x => x.Key.StartsWith("business."))
            .ToDictionaryAsync(x => x.Key, x => x.Value);
        if (!string.IsNullOrWhiteSpace(s.GetValueOrDefault("business.email"))) Email = s["business.email"];
        var city = $"{s.GetValueOrDefault("business.postalCode")} {s.GetValueOrDefault("business.city")}".Trim();
        if (city.Length > 0) Address = city;
    }

    public async Task<IActionResult> OnPostAsync(bool petitsPots)
    {
        await LoadAsync();
        PetitsPots = petitsPots;
        // Anti-spam : un robot remplit le champ caché.
        if (!string.IsNullOrEmpty(Website))
        {
            Sent = true;
            return Page();
        }
        if (!ModelState.IsValid) return Page();

        _db.ContactMessages.Add(new ContactMessage
        {
            Name = Input.Name.Trim(),
            Email = Input.Email.Trim(),
            Subject = Input.Subject.Trim(),
            Body = Input.Body.Trim()
        });
        await _db.SaveChangesAsync();
        Sent = true;
        ModelState.Clear();
        return Page();
    }
}
