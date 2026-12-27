using GuysBee.Areas.Admin.Pages.Textes;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.Carte;

/// <summary>Les prix sont des montants sans « € » ; OldPrice n'est rempli que pendant une promotion.</summary>
public record CardFormat(int Id, string Label, string Price, string? OldPrice, bool Selected);
public record CardProduct(int Id, int RangeId, string Name, string? Photo, bool NoneForSale, List<CardFormat> Formats,
    int? PhotoId = null, List<int>? PhotoIds = null);
public record CardPhoto(int Id, string Src, string Large, string Thumb, string Alt);
public record CardFont(string Id, string Label, string Stack, string? Family = null, string? Url = null);
public record CardRange(int Id, string Name);
public record CardOffer(string Key, string Name, string? Price, string? Amount = null, string? Suffix = null);
public record CardGroup(string Key, string Title, List<CardOffer> Items);

/// <summary>Prépare les données de l'image à partager ; le dessin est fait dans le navigateur (admin-carte.js).</summary>
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly FontLibrary _fonts;
    private readonly GalleryService _gallery;
    private readonly MetaCardOptions _metaOptions;
    private readonly MetaCardConnectionStore _metaConnections;

    public IndexModel(AppDbContext db, FontLibrary fonts, GalleryService gallery,
        MetaCardOptions metaOptions, MetaCardConnectionStore metaConnections)
    {
        _db = db;
        _fonts = fonts;
        _gallery = gallery;
        _metaOptions = metaOptions;
        _metaConnections = metaConnections;
    }

    public List<CardPhoto> Photos { get; private set; } = new();
    public List<CardFont> Fonts { get; private set; } = new();
    public List<CardTemplate> Templates { get; private set; } = new();
    public List<Holiday> CardHolidays { get; private set; } = new();
    public List<(Holiday Holiday, DateOnly Date, int Days)> Upcoming { get; private set; } = new();
    public Dictionary<string, System.Text.Json.JsonElement> HolidayVersions { get; private set; } = new();
    public SiteHoliday? Publication { get; private set; }
    public string? InitialHoliday { get; private set; }
    public int? BackgroundId { get; private set; }

    public List<CardProduct> Products { get; private set; } = new();
    public List<CardRange> Ranges { get; private set; } = new();
    public List<CardGroup> Groups { get; private set; } = new();
    public string Brand { get; private set; } = "GUY's Bee";
    public string Logo { get; private set; } = "/img/logo.jpg";
    public string? Background { get; private set; }
    public string? TitleFontFile { get; private set; }
    public string? TitleFontStack { get; private set; }
    public string Headline { get; private set; } = "";
    public string Tagline { get; private set; } = "";
    public string Invitation { get; private set; } = "";
    public string ContactLine { get; private set; } = "";
    public string SocialLine { get; private set; } = "";
    public string QrLink { get; private set; } = "";
    public bool CanConnectMeta => _metaOptions.AvailableOn(Request.Host);
    public MetaCardTargets? MetaTargets { get; private set; }

    public IActionResult OnGetQr(string? link) =>
        WebQrCode.IsWebLink(link) && !WebQrCode.IsTooLong(link)
            ? File(WebQrCode.Png(link), "image/png")
            : BadRequest();

    public async Task OnGetAsync(string? fete = null)
    {
        if (CanConnectMeta)
            MetaTargets = (await _metaConnections.ReadAsync(HttpContext.RequestAborted))?.Targets;
        var settings = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        string Setting(string key) => settings.GetValueOrDefault(key)?.Trim() ?? "";

        var today = DateOnly.FromDateTime(DateTime.Now);
        CardHolidays = HolidayStore.All(settings.GetValueOrDefault(HolidayStore.CustomKey), today.Year);
        Upcoming = Holidays.Upcoming(CardHolidays, today);
        HolidayVersions = HolidayStore.ReadVersions(settings.GetValueOrDefault(HolidayStore.VersionsKey));
        Publication = SiteHoliday.Read(settings.GetValueOrDefault(SiteHoliday.Key)) is { } site && site.End >= today ? site : null;
        InitialHoliday = CardHolidays.Any(h => h.Id == fete) ? fete : null;

        if (Setting("business.name") is { Length: > 0 } brand) Brand = brand;
        if (Setting(LogoModel.LogoKey) is { Length: > 0 } logo) Logo = MediaUrls.Src(logo, 480);

        var fontId = Setting(FontChoices.TitleKey);
        if (fontId.StartsWith("custom:") && _fonts.IsValid(fontId))
            TitleFontFile = "/fonts/custom/" + Uri.EscapeDataString(fontId["custom:".Length..]);
        else
            TitleFontStack = FontChoices.StackFor(fontId);

        var hero = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image && m.ShowInHero)
            .OrderBy(m => m.SortOrder).FirstOrDefaultAsync();
        if (hero is not null)
        {
            Background = MediaUrls.Src(hero, 1200);
            BackgroundId = hero.Id;
        }

        Fonts = _fonts.All().Where(f => f.Id.Length > 0).Select(f => f.Id.StartsWith("custom:")
            ? new CardFont(f.Id, f.Label, f.Stack, FontLibrary.FamilyOf(f.Id), "/fonts/custom/" + Uri.EscapeDataString(f.Id["custom:".Length..]))
            : new CardFont(f.Id, f.Label, f.Stack)).ToList();
        Templates = CardTemplates.Read(settings.GetValueOrDefault(CardTemplates.SettingKey));

        var city = Setting("business.city");
        Headline = Pick("Nos miels et nos rendez-vous à la ruche", "Our honey and days at the hive");
        Tagline = city.Length > 0
            ? Pick($"Récoltés et préparés à {city}", $"Harvested and prepared in {city}")
            : Pick("De la ruche au pot, avec patience", "From hive to jar, with patience");
        Invitation = Pick("Commandez ou passez nous voir !", "Order or come and see us!");

        var host = Request.Host.Host;
        var website = host == "localhost" || System.Net.IPAddress.TryParse(host, out _) ? "" : host;
        ContactLine = string.Join("  ·  ",
            new[] { website, Setting("business.phone"), Setting("business.email") }.Where(x => x.Length > 0));

        var qrIdea = MarketingIdeas.Read(settings.GetValueOrDefault(MarketingIdeas.Key(MarketingIdea.ProductQr)));
        QrLink = MarketingIdeas.NormalizePublicOrigin(qrIdea.PublicOrigin)
            ?? (website.Length > 0 ? "https://" + website : "");

        var instagram = Setting("social.instagram").TrimStart('@');
        var facebook = Setting("social.facebook");
        var socials = new List<string>();
        if (instagram.Length > 0) socials.Add("Instagram @" + instagram);
        if (facebook.Length > 0)
            socials.Add(TextTools.IsWebAddress(facebook) ? Pick("Aussi sur Facebook", "Also on Facebook") : "Facebook " + facebook);
        SocialLine = string.Join("  ·  ", socials);

        await LoadProductsAsync();
        await LoadOffersAsync();
    }

    public async Task<IActionResult> OnPostTemplateAsync([FromBody] CardTemplateRequest? request) =>
        new JsonResult(await CardTemplates.SaveAsync(_db, request));

    public async Task<IActionResult> OnPostDeleteTemplateAsync([FromBody] CardTemplateRequest? request) =>
        new JsonResult(await CardTemplates.DeleteAsync(_db, request?.Name));

    public async Task<IActionResult> OnPostHolidayAsync([FromBody] HolidayCreateRequest? request) =>
        new JsonResult(await HolidayStore.CreateAsync(_db, request));

    public async Task<IActionResult> OnPostDeleteHolidayAsync([FromBody] HolidayVersionRequest? request) =>
        new JsonResult(await HolidayStore.DeleteAsync(_db, request?.Id));

    public async Task<IActionResult> OnPostHolidayVersionAsync([FromBody] HolidayVersionRequest? request) =>
        new JsonResult(await HolidayStore.SaveVersionAsync(_db, request));

    public async Task<IActionResult> OnPostResetHolidayVersionAsync([FromBody] HolidayVersionRequest? request) =>
        new JsonResult(await HolidayStore.ResetVersionAsync(_db, request?.Id));

    public async Task<IActionResult> OnPostPublishHolidayAsync([FromBody] HolidayPublishRequest? request) =>
        new JsonResult(await HolidayStore.PublishAsync(_db, request));

    public async Task<IActionResult> OnPostUnpublishHolidayAsync() =>
        new JsonResult(await HolidayStore.UnpublishAsync(_db));

    // Les photos publiées, plus celles déjà attachées à un produit ou au bandeau d'accueil.
    private async Task LoadPhotosAsync(IEnumerable<MediaAsset> attached)
    {
        var published = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image)
            .OrderBy(m => m.SortOrder).ThenByDescending(m => m.Id)
            .ToListAsync();
        Photos = attached.Concat(published).Where(m => m.Kind == MediaKind.Image).DistinctBy(m => m.Id)
            .Select(m => new CardPhoto(m.Id, MediaUrls.Src(m, 800), MediaUrls.Src(m, 1200), MediaUrls.Src(m, 480), MediaUrls.Alt(m)))
            .ToList();
    }

    private async Task LoadProductsAsync()
    {
        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();
        var now = DateTime.Now;
        var galleries = await _gallery.LoadAsync(GalleryOwner.Product);
        var hero = BackgroundId is { } heroId ? await _db.MediaAssets.AsNoTracking().FirstOrDefaultAsync(m => m.Id == heroId) : null;
        await LoadPhotosAsync(products.Select(p => p.MainMedia).Concat(galleries.Values.SelectMany(g => g)).Append(hero).OfType<MediaAsset>());

        foreach (var p in products.OrderBy(p => p.Category?.SortOrder ?? int.MaxValue).ThenBy(p => p.SortOrder).ThenBy(p => p.Id))
        {
            if (p.Variants.Count == 0) continue;
            // Sans aucun format en vente, la carte garde quand même les prix : c'est aussi un tarif à montrer.
            var noneForSale = !p.Variants.Any(v => v.IsActive);
            var formats = p.Variants.OrderBy(v => v.Price).Select(v => new CardFormat(
                v.Id,
                Pick(v.Label, v.LabelEn),
                Amount(v.EffectivePrice(now)),
                v.IsOnPromo(now) ? Amount(v.Price) : null,
                noneForSale || v.IsActive)).ToList();
            var rangeId = p.Category?.Id ?? 0;
            if (Ranges.All(r => r.Id != rangeId))
                Ranges.Add(new CardRange(rangeId, p.Category is { } c ? Pick(c.Name, c.NameEn) : Pick("Autres produits", "Other products")));
            Products.Add(new CardProduct(p.Id, rangeId, Pick(p.Name, p.NameEn),
                p.MainMedia is { } media ? MediaUrls.Src(media, 800) : null, noneForSale, formats, p.MainMedia?.Id,
                new[] { p.MainMedia }.Concat(galleries.GetValueOrDefault(p.Id) ?? new()).OfType<MediaAsset>().Select(m => m.Id).Distinct().ToList()));
        }
    }

    private async Task LoadOffersAsync()
    {
        var workshops = await _db.Workshops.AsNoTracking().Where(w => w.IsVisible).OrderBy(w => w.SortOrder).ToListAsync();
        var services = await _db.Prestations.AsNoTracking().Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ToListAsync();
        var plans = await _db.SponsorshipPlans.AsNoTracking().Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ToListAsync();

        Groups = new List<CardGroup>
        {
            new("w", Pick("Animations au rucher", "Days at the apiary"), workshops.Select(w => new CardOffer(
                "w" + w.Id, Pick(w.Name, w.NameEn), $"{Money(w.Price)} / {Pick("pers.", "person")}",
                Amount(w.Price), $" / {Pick("pers.", "person")}")).ToList()),
            new("s", Pick("Prestations", "Services"), services.Select(s => new CardOffer(
                "s" + s.Id, Pick(s.Title, s.TitleEn), Pick(s.PriceInfo, s.PriceInfoEn))).ToList()),
            new("p", Pick("Parrainage de ruche", "Hive sponsorship"), plans.Select(p => new CardOffer(
                "p" + p.Id, Pick(p.Name, p.NameEn), $"{Money(p.MonthlyEquivalent)} / {Pick("mois", "month")} · {Pick("valable 12 mois", "valid 12 months")}")).ToList())
        }.Where(g => g.Items.Count > 0).ToList();
    }

    /// <summary>Reporte sur le site les retouches faites sur l'image.</summary>
    public async Task<IActionResult> OnPostSaveAsync([FromBody] List<LiveEdit>? edits) =>
        new JsonResult(await LiveEdits.SaveAsync(_db, edits));

    private static string Amount(decimal value) => value.ToString("0.00");

    private static string Money(decimal value) => Amount(value) + " €";
}
