using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Animations;

[RequestSizeLimit(GalleryService.MaxRequestBytes)]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;
    private readonly GalleryService _gallery;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner, GalleryService gallery)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
        _gallery = gallery;
    }

    public List<Workshop> Workshops { get; private set; } = new();
    public List<WorkshopSession> Upcoming { get; private set; } = new();
    public ExperienceBanner Banner { get; private set; } = new();
    public List<SchoolProposal> Proposals { get; private set; } = new();
    public Dictionary<int, List<MediaAsset>> Extras { get; private set; } = new();
    public List<MediaAsset> Photos { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Banner = await ExperienceBanners.LoadAsync(_db, ExperienceBanners.Animations);
        Proposals = await SchoolProposals.LoadAsync(_db);
        Workshops = await _db.Workshops.AsNoTracking().Include(w => w.Media).OrderBy(w => w.SortOrder).ToListAsync();
        Extras = await _gallery.LoadAsync(GalleryOwner.Workshop);
        Photos = await AdminPhoto.LibraryAsync(_db);
        Upcoming = await _db.WorkshopSessions.AsNoTracking().Include(s => s.Workshop).Include(s => s.Bookings)
            .Where(s => s.StartsAt >= DateTime.Today.AddDays(-1)).OrderBy(s => s.StartsAt).ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveBannerAsync(ExperienceBanner banner)
    {
        if (string.IsNullOrWhiteSpace(banner.Title))
        {
            TempData["Error"] = SiteText.Pick("Le grand titre du bandeau est obligatoire.", "The banner title is required.");
            return RedirectToPage();
        }
        if (!string.IsNullOrWhiteSpace(banner.ButtonUrl) && !TextTools.IsSafeUrl(banner.ButtonUrl))
        {
            TempData["Error"] = SiteText.Pick("Le lien du bouton n'est pas valide.", "The button link is not valid.");
            return RedirectToPage();
        }

        banner.Lead = _cleaner.Clean(banner.Lead);
        banner.LeadEn = string.IsNullOrWhiteSpace(banner.LeadEn) ? "" : _cleaner.Clean(banner.LeadEn);
        banner.ButtonUrl = string.IsNullOrWhiteSpace(banner.ButtonUrl) ? "" : TextTools.LocalPath(banner.ButtonUrl);
        await ExperienceBanners.SaveAsync(_db, ExperienceBanners.Animations, banner);
        TempData["Message"] = SiteText.Pick("Bandeau des animations enregistré.", "Workshop banner saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveSchoolProposalAsync([Bind(Prefix = "proposal")] SchoolProposal proposal)
    {
        if (string.IsNullOrWhiteSpace(proposal.Title))
        {
            TempData["Error"] = SiteText.Pick("Le titre de la proposition est obligatoire.", "Enter a title for this proposal.");
            return RedirectToPage();
        }
        if (!string.IsNullOrWhiteSpace(proposal.ButtonUrl) && !TextTools.IsSafeUrl(proposal.ButtonUrl))
        {
            TempData["Error"] = SiteText.Pick("Le lien du bouton est invalide.", "The button link is not valid.");
            return RedirectToPage();
        }

        proposal.ButtonUrl = string.IsNullOrWhiteSpace(proposal.ButtonUrl) ? "" : TextTools.LocalPath(proposal.ButtonUrl);
        SchoolProposals.Clean(proposal, _cleaner);
        var proposals = await SchoolProposals.LoadAsync(_db);
        var index = proposals.FindIndex(p => p.Id == proposal.Id);
        if (index < 0) return NotFound();
        proposals[index] = proposal;
        await SchoolProposals.SaveAsync(_db, proposals);
        TempData["Message"] = SiteText.Pick("La proposition est enregistrée.", "The proposal is saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSchoolProposalAsync()
    {
        var proposals = await SchoolProposals.LoadAsync(_db);
        proposals.Add(SchoolProposals.CreateNew());
        await SchoolProposals.SaveAsync(_db, proposals);
        TempData["Message"] = SiteText.Pick("Proposition ajoutée : ouvrez sa fiche pour la compléter puis affichez-la.", "Proposal added. Open its card to complete it, then show it.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveSchoolProposalAsync(Guid id, int direction)
    {
        var proposals = await SchoolProposals.LoadAsync(_db);
        var index = proposals.FindIndex(p => p.Id == id);
        var target = index + (direction < 0 ? -1 : 1);
        if (index < 0) return NotFound();
        if (target >= 0 && target < proposals.Count)
            (proposals[index], proposals[target]) = (proposals[target], proposals[index]);
        await SchoolProposals.SaveAsync(_db, proposals);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSchoolProposalAsync(Guid id)
    {
        var proposals = await SchoolProposals.LoadAsync(_db);
        var proposal = proposals.FirstOrDefault(p => p.Id == id);
        if (proposal is null) return NotFound();
        proposals.Remove(proposal);
        await SchoolProposals.SaveAsync(_db, proposals);
        TempData["Message"] = SiteText.Pick($"« {proposal.Title} » supprimée.", $"‘{SiteText.Pick(proposal.Title, proposal.TitleEn)}’ deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveWorkshopAsync(int id, string name, string? nameEn, string? description,
        string? descriptionEn, string? conditions, string? conditionsEn, decimal price, bool requiresSuit,
        bool isVisible, IFormFile? photo, bool removePhoto, bool isFamilyFriendly, [Bind(Prefix = "gallery")] GalleryInput gallery)
    {
        var workshop = await _db.Workshops.FindAsync(id);
        if (workshop is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || price < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom et le tarif sont obligatoires.", "Enter a name and a valid price.");
            return RedirectToPage();
        }
        var previousMain = workshop.MediaId;
        workshop.Name = name.Trim();
        workshop.NameEn = NullIfWhite(nameEn);
        workshop.Description = _cleaner.Clean(description);
        workshop.DescriptionEn = NullIfWhite(descriptionEn) is { } den ? _cleaner.Clean(den) : null;
        workshop.Conditions = _cleaner.Clean(conditions);
        workshop.ConditionsEn = NullIfWhite(conditionsEn) is { } en ? _cleaner.Clean(en) : null;
        workshop.Price = price;
        workshop.RequiresSuit = requiresSuit;
        workshop.IsFamilyFriendly = isFamilyFriendly;
        workshop.IsVisible = isVisible;
        if (removePhoto) workshop.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                workshop.MediaId = await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
            }
            catch (Exception ex) { TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB."); return RedirectToPage(); }
        }
        await _db.SaveChangesAsync();
        var photos = await _gallery.SaveAsync(GalleryOwner.Workshop, workshop.Id, gallery, previousMain, workshop.MediaId);
        workshop.MediaId = photos.MainMediaId;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Animation enregistrée.", "Workshop saved.");
        if (photos.Errors.Count > 0) TempData["Error"] = string.Join(" ", photos.Errors);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddWorkshopAsync()
    {
        var order = (await _db.Workshops.MaxAsync(w => (int?)w.SortOrder) ?? 0) + 1;
        _db.Workshops.Add(new Workshop { Name = "Nouvelle animation", Description = "Décrivez cette animation.", Conditions = "Durée, tenue conseillée, accès et conditions pratiques.", Price = 12m, SortOrder = order });
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSessionAsync(int workshopId, DateTime startsAt, int durationMinutes, int capacity, string? location, string? specificConditions)
    {
        if (!await _db.Workshops.AnyAsync(w => w.Id == workshopId)) return NotFound();
        if (startsAt <= DateTime.Now || durationMinutes < 15 || capacity < 1)
        {
            TempData["Error"] = SiteText.Pick("Choisissez une date future, une durée et une capacité valides.", "Choose a future date, at least 15 minutes and at least one place.");
            return RedirectToPage();
        }
        _db.WorkshopSessions.Add(new WorkshopSession { WorkshopId = workshopId, StartsAt = startsAt, DurationMinutes = durationMinutes, Capacity = capacity, Location = NullIfWhite(location), SpecificConditions = NullIfWhite(specificConditions) });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Créneau ajouté au calendrier.", "Session added to the calendar.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteWorkshopAsync(int id)
    {
        var workshop = await _db.Workshops.Include(w => w.Sessions).ThenInclude(s => s.Bookings)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (workshop is null) return NotFound();
        if (workshop.Sessions.Any(s => s.Bookings.Count > 0))
        {
            TempData["Error"] = SiteText.Pick("Cette animation possède des inscriptions. Masquez-la plutôt que de la supprimer.", "This workshop has bookings. Hide it instead of deleting it.");
            return RedirectToPage();
        }
        _db.Workshops.Remove(workshop);
        await _gallery.StageRemovalAsync(GalleryOwner.Workshop, workshop.Id);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Animation supprimée.", "Workshop deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleSessionAsync(int id)
    {
        var session = await _db.WorkshopSessions.FindAsync(id);
        if (session is null) return NotFound();
        session.IsVisible = !session.IsVisible;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSessionAsync(int id)
    {
        var session = await _db.WorkshopSessions.Include(s => s.Bookings).FirstOrDefaultAsync(s => s.Id == id);
        if (session is null) return NotFound();
        if (session.Bookings.Count > 0)
        {
            TempData["Error"] = SiteText.Pick("Ce créneau possède des inscriptions. Masquez-le plutôt que de le supprimer.", "This session has bookings. Hide it instead of deleting it.");
            return RedirectToPage();
        }
        _db.WorkshopSessions.Remove(session);
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public static int Occupied(WorkshopSession session) => session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
