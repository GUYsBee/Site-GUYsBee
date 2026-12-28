using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.IdeeNouvelle;

public class IndexModel(AppDbContext db, IHtmlCleaner cleaner) : PageModel
{
    [BindProperty] public MarketingIdeaContent Input { get; set; } = new();
    public MarketingIdeaDefinition Current { get; private set; } = null!;
    public IReadOnlyList<SelectListItem> Products { get; private set; } = [];
    public IReadOnlyList<SelectListItem> Photos { get; private set; } = [];
    public IReadOnlySet<MarketingIdea> EnabledIdeas { get; private set; } = new HashSet<MarketingIdea>();
    public MarketingIdea Idea => Current.Idea;
    public string? SavedQrOrigin { get; private set; }
    public string? CustomQrUrl { get; private set; }
    public IdeaImpact Impact { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(MarketingIdea? idea, CancellationToken ct)
    {
        if (!SelectIdea(idea)) return BadRequest();
        var saved = await LoadSavedIdeasAsync(ct);
        Input = saved;
        await PrepareFormAsync(ct);
        await BuildImpactAsync(saved, null, ct);
        return Page();
    }

    /// <summary>Actualise l'aperçu pendant la saisie, sans rien enregistrer.</summary>
    public async Task<IActionResult> OnPostApercuAsync(MarketingIdea? idea, string? vue, CancellationToken ct)
    {
        if (!SelectIdea(idea) || idea is null) return BadRequest();
        CleanRichText();
        var saved = await LoadSavedIdeasAsync(ct);
        await BuildImpactAsync(saved, vue, ct);
        return Partial("_IdeaImpact", Impact);
    }

    private async Task BuildImpactAsync(MarketingIdeaContent saved, string? view, CancellationToken ct) =>
        Impact = await new IdeaImpactBuilder(db, Url, Idea).BuildAsync(saved, Input, view, HttpContext.Session, ct);

    public async Task<IActionResult> OnPostAsync(MarketingIdea? idea, CancellationToken ct)
    {
        if (!SelectIdea(idea) || idea is null) return BadRequest();
        CleanRichText();
        if (Input.Rows.Count > MarketingIdeas.RowCount(Idea))
            ModelState.AddModelError("", SiteText.Pick("Trop de lignes ont été envoyées.", "Too many rows were submitted."));
        await PrepareFormAsync(ct);
        ValidateInput();
        if (!ModelState.IsValid)
        {
            await BuildImpactAsync(await LoadSavedIdeasAsync(ct), MarketingPreview.Draft, ct);
            return Page();
        }

        if (Idea == MarketingIdea.ProductQr)
            Input.PublicOrigin = MarketingIdeas.NormalizePublicOrigin(Input.PublicOrigin);
        await MarketingIdeas.SaveAsync(db, Idea, Input, ct);
        TempData["Message"] = SiteText.Pick("Les réglages de cette idée ont été enregistrés.", "These idea settings were saved.");
        return RedirectToPage(new { idea = Idea });
    }

    public async Task<IActionResult> OnGetQrAsync(int productId, CancellationToken ct)
    {
        var saved = await MarketingIdeas.LoadAsync(db, MarketingIdea.ProductQr, ct);
        if (!saved.Enabled || MarketingIdeas.NormalizePublicOrigin(saved.PublicOrigin) is not { } origin)
            return NotFound();

        var slug = await db.Products.AsNoTracking().Where(p => p.Id == productId && p.IsActive)
            .Select(p => p.Slug).SingleOrDefaultAsync(ct);
        if (slug is null) return NotFound();
        var path = Url.Page("/Produits/Detail", new { area = "", slug });
        if (path is null) return NotFound();

        return DownloadQr(origin + path, $"guysbee-qr-{productId}.png");
    }

    public async Task<IActionResult> OnPostCustomQrAsync(string? customQrUrl, CancellationToken ct)
    {
        CustomQrUrl = customQrUrl?.Trim();
        if (!WebQrCode.IsWebLink(CustomQrUrl))
        {
            ModelState.AddModelError(nameof(CustomQrUrl), SiteText.Pick(
                "Collez un lien web complet commençant par https:// ou http://, sans identifiants.",
                "Paste a full web link starting with https:// or http://, without credentials."));
        }
        else if (WebQrCode.IsTooLong(CustomQrUrl))
        {
            ModelState.AddModelError(nameof(CustomQrUrl), SiteText.Pick(
                "Ce lien est trop long pour le QR code. Utilisez un lien plus court.",
                "This link is too long for the QR code. Use a shorter link."));
        }
        else
        {
            return DownloadQr(CustomQrUrl, "guysbee-qr-lien.png");
        }

        return await OnGetAsync(MarketingIdea.ProductQr, ct);
    }

    private FileContentResult DownloadQr(string target, string fileName) =>
        File(WebQrCode.Png(target), "image/png", fileName);

    private bool SelectIdea(MarketingIdea? idea)
    {
        var definition = MarketingIdeas.All.FirstOrDefault(d => d.Idea == (idea ?? MarketingIdea.Tasting));
        if (definition is null || ModelState["idea"]?.Errors.Count > 0) return false;
        Current = definition;
        return true;
    }

    private async Task<MarketingIdeaContent> LoadSavedIdeasAsync(CancellationToken ct)
    {
        var keys = MarketingIdeas.All.Select(d => MarketingIdeas.Key(d.Idea)).ToArray();
        var values = await db.SiteSettings.AsNoTracking().Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        var saved = MarketingIdeas.All.ToDictionary(d => d.Idea, d => MarketingIdeas.Read(values.GetValueOrDefault(MarketingIdeas.Key(d.Idea))));
        EnabledIdeas = saved.Where(pair => pair.Value.Enabled).Select(pair => pair.Key).ToHashSet();
        var current = saved[Idea];
        if (Idea == MarketingIdea.ProductQr && current.Enabled)
            SavedQrOrigin = MarketingIdeas.NormalizePublicOrigin(current.PublicOrigin);
        return current;
    }

    private async Task PrepareFormAsync(CancellationToken ct)
    {
        if (Idea is MarketingIdea.Tasting or MarketingIdea.Gifts or MarketingIdea.Harvest or MarketingIdea.ProductQr)
        {
            var products = db.Products.AsNoTracking().Where(p => p.IsActive);
            if (Idea is MarketingIdea.Tasting or MarketingIdea.Harvest)
                products = products.Where(p => p.Category != null && p.Category.Slug == "miels");
            else if (Idea == MarketingIdea.Gifts)
                products = products.InRange(MarketingSeeder.GiftRangeSlug);

            Products = await products.OrderBy(p => p.Name)
                .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct);
        }

        if (MarketingIdeas.HasPhoto(Idea))
        {
            Photos = await db.MediaAssets.AsNoTracking()
                .Where(p => p.Status == MediaStatus.Published && p.Kind == MediaKind.Image)
                .OrderBy(p => p.Caption ?? p.SourceFileName)
                .Select(p => new SelectListItem(p.Caption ?? p.SourceFileName, p.Id.ToString())).ToListAsync(ct);
        }

        while (Input.Rows.Count < MarketingIdeas.RowCount(Idea)) Input.Rows.Add(new());
    }

    private void ValidateInput()
    {
        if (!Input.Enabled) return;

        if (Input.ProductId is int product && Idea == MarketingIdea.Harvest && !Has(Products, product))
            ModelState.AddModelError("Input.ProductId", SiteText.Pick("Choisissez un miel visible dans le catalogue.", "Choose a visible honey from the catalogue."));
        if (Input.MediaId is int photo && MarketingIdeas.HasPhoto(Idea) && !Has(Photos, photo))
            ModelState.AddModelError("Input.MediaId", SiteText.Pick("Choisissez une photo publiée.", "Choose a published photo."));

        var rows = Input.Rows.Take(MarketingIdeas.RowCount(Idea)).ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if ((Idea is MarketingIdea.Tasting or MarketingIdea.Gifts) && row.ProductId is int id && !Has(Products, id))
                ModelState.AddModelError($"Input.Rows[{i}].ProductId", SiteText.Pick("Ce produit n’est plus disponible dans la liste.", "This product is no longer available in the list."));
            if (Idea == MarketingIdea.Tasting && row.ProductId is null && row.HasTastingDetails)
                ModelState.AddModelError($"Input.Rows[{i}].ProductId", SiteText.Pick("Choisissez le miel à décrire.", "Choose the honey to describe."));
            if (Idea == MarketingIdea.Gifts && row.Label is null && (row.ProductId is not null || row.Description is not null || row.LabelEn is not null))
                ModelState.AddModelError($"Input.Rows[{i}].Label", SiteText.Pick("Indiquez le nom de l’occasion.", "Enter the name of the occasion."));
        }

        if (Idea == MarketingIdea.ProductQr && MarketingIdeas.NormalizePublicOrigin(Input.PublicOrigin) is null)
            ModelState.AddModelError("Input.PublicOrigin", SiteText.Pick("Indiquez l’adresse HTTPS publique du site, sans page ni paramètres.", "Enter the public HTTPS site address, without a page or parameters."));
        if (Idea == MarketingIdea.Tasting && !rows.Any(r => r.ProductId.HasValue))
            ModelState.AddModelError("", SiteText.Pick("Choisissez au moins un miel à décrire.", "Choose at least one honey to describe."));
        if (Idea == MarketingIdea.Tasting && rows.Where(r => r.ProductId.HasValue).GroupBy(r => r.ProductId).Any(g => g.Count() > 1))
            ModelState.AddModelError("", SiteText.Pick("Un même miel ne peut figurer qu’une seule fois.", "Each honey can only appear once."));
        if (Idea == MarketingIdea.Tasting && rows.Any(r => r.ProductId.HasValue && !r.HasTastingDetails))
            ModelState.AddModelError("", SiteText.Pick("Ajoutez au moins un repère de dégustation pour chaque miel choisi.", "Enter at least one tasting detail for each selected honey."));
        if (Idea == MarketingIdea.Gifts && !rows.Any(r => r.Label is not null))
            ModelState.AddModelError("", SiteText.Pick("Renseignez au moins une occasion.", "Enter at least one occasion."));
        if (Idea == MarketingIdea.Harvest)
        {
            if (!Input.ProductId.HasValue)
                ModelState.AddModelError("Input.ProductId", SiteText.Pick("Choisissez le miel de cette récolte.", "Choose the honey from this harvest."));
            if (!DateOnly.TryParseExact(Input.HarvestMonth + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                ModelState.AddModelError("Input.HarvestMonth", SiteText.Pick("Indiquez le mois de récolte.", "Enter the harvest month."));
        }
        if ((Idea is MarketingIdea.Harvest or MarketingIdea.Event) && !Input.MediaId.HasValue)
            ModelState.AddModelError("Input.MediaId", SiteText.Pick("Choisissez une photo publiée pour illustrer cette idée.", "Choose a published photo to illustrate this idea."));
        if ((Idea is MarketingIdea.Harvest or MarketingIdea.Sponsorship or MarketingIdea.Event or MarketingIdea.FamilyVisit) && Input.Body is null)
            ModelState.AddModelError("Input.Body", SiteText.Pick("Ajoutez un texte de présentation avant de publier.", "Add an introductory text before publishing."));
    }

    private static bool Has(IReadOnlyList<SelectListItem> choices, int id) => choices.Any(p => p.Value == id.ToString());

    private void CleanRichText()
    {
        Input.Body = Clean(Input.Body);
        Input.BodyEn = Clean(Input.BodyEn);
        string? Clean(string? value)
        {
            var clean = cleaner.Clean(value);
            return string.IsNullOrWhiteSpace(RichText.PlainText(clean)) ? null : clean;
        }
    }
}
