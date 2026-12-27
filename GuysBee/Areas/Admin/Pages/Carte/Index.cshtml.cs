using GuysBee.Areas.Admin.Pages.Textes;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.Carte;

public record CardFormat(int Id, string Label, string Price, string? OldPrice, bool Selected);
public record CardProduct(string Name, string? Photo, bool NoneForSale, List<CardFormat> Formats);
public record CardOffer(string Key, string Name, string? Price);
public record CardGroup(string Title, List<CardOffer> Items);

/// <summary>Prépare les données de l'image à partager ; le dessin est fait dans le navigateur (admin-carte.js).</summary>
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly FontLibrary _fonts;

    public IndexModel(AppDbContext db, FontLibrary fonts)
    {
        _db = db;
        _fonts = fonts;
    }

    public List<CardProduct> Products { get; private set; } = new();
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

    public async Task OnGetAsync()
    {
        var settings = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        string Setting(string key) => settings.GetValueOrDefault(key)?.Trim() ?? "";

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
        if (hero is not null) Background = MediaUrls.Src(hero, 1200);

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

    private async Task LoadProductsAsync()
    {
        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();
        var now = DateTime.Now;

        foreach (var p in products.OrderBy(p => p.Category?.SortOrder ?? int.MaxValue).ThenBy(p => p.SortOrder).ThenBy(p => p.Id))
        {
            if (p.Variants.Count == 0) continue;
            // Sans aucun format en vente, la carte garde quand même les prix : c'est aussi un tarif à montrer.
            var noneForSale = !p.Variants.Any(v => v.IsActive);
            var formats = p.Variants.OrderBy(v => v.Price).Select(v => new CardFormat(
                v.Id,
                Pick(v.Label, v.LabelEn),
                Money(v.EffectivePrice(now)),
                v.IsOnPromo(now) ? Money(v.Price) : null,
                noneForSale || v.IsActive)).ToList();
            Products.Add(new CardProduct(Pick(p.Name, p.NameEn),
                p.MainMedia is { } media ? MediaUrls.Src(media, 800) : null, noneForSale, formats));
        }
    }

    private async Task LoadOffersAsync()
    {
        var workshops = await _db.Workshops.AsNoTracking().Where(w => w.IsVisible).OrderBy(w => w.SortOrder).ToListAsync();
        var services = await _db.Prestations.AsNoTracking().Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ToListAsync();
        var plans = await _db.SponsorshipPlans.AsNoTracking().Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ToListAsync();

        Groups = new List<CardGroup>
        {
            new(Pick("Animations au rucher", "Days at the apiary"), workshops.Select(w => new CardOffer(
                "w" + w.Id, Pick(w.Name, w.NameEn), $"{Money(w.Price)} / {Pick("pers.", "person")}")).ToList()),
            new(Pick("Prestations", "Services"), services.Select(s => new CardOffer(
                "s" + s.Id, Pick(s.Title, s.TitleEn), Pick(s.PriceInfo, s.PriceInfoEn))).ToList()),
            new(Pick("Parrainage de ruche", "Hive sponsorship"), plans.Select(p => new CardOffer(
                "p" + p.Id, Pick(p.Name, p.NameEn), $"{Money(p.MonthlyEquivalent)} / {Pick("mois", "month")} · {Pick("valable 12 mois", "valid 12 months")}")).ToList())
        }.Where(g => g.Items.Count > 0).ToList();
    }

    private static string Money(decimal value) => value.ToString("0.00") + " €";
}
