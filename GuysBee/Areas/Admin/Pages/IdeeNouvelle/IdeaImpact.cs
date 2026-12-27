using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.IdeeNouvelle;

public sealed record IdeaImpact(
    bool Enabled, string View, string Unchanged, IReadOnlyList<ImpactZone> Zones,
    IReadOnlyList<ImpactCondition> Conditions, ImpactQr? Qr);

/// <summary>Une page du site touchée par l'idée. <see cref="Edits"/> : un bloc existant change de texte.</summary>
public sealed record ImpactZone(
    string Page, string Explanation, string Selector, bool Edits, string BeforeUrl, string AfterUrl,
    IReadOnlyList<string> Missing);

public sealed record ImpactCondition(string Id, bool Done, string Text);

public sealed record ImpactQr(string Product, MediaAsset? Photo, string Image, string Target, string PageUrl);

public sealed class IdeaImpactBuilder(AppDbContext db, IUrlHelper url, MarketingIdea idea)
{
    public async Task<IdeaImpact> BuildAsync(
        MarketingIdeaContent saved, MarketingIdeaContent draft, string? view, ISession session, CancellationToken ct)
    {
        if (view is not (MarketingPreview.Draft or MarketingPreview.Example))
            view = HasInput(draft) ? MarketingPreview.Draft : MarketingPreview.Example;

        var content = view == MarketingPreview.Draft ? draft : await ExampleAsync(ct);
        MarketingPreview.Store(session, idea, view, content);
        await session.CommitAsync(ct);

        var conditions = await ConditionsAsync(content, ct);
        return new IdeaImpact(
            saved.Enabled, view, Unchanged(),
            await ZonesAsync(content, view, conditions, ct),
            view == MarketingPreview.Draft ? conditions : await ConditionsAsync(draft, ct),
            idea == MarketingIdea.ProductQr ? await QrAsync(draft, ct) : null);
    }

    private static bool HasInput(MarketingIdeaContent c) =>
        c.Title is not null || c.Body is not null || c.ProductId is not null || c.MediaId is not null
        || c.PublicOrigin is not null || c.Rows.Any(r => r.ProductId is not null || r.Label is not null || r.HasTastingDetails);

    private IQueryable<Product> Honeys => db.Products.AsNoTracking()
        .Where(p => p.IsActive && p.Category != null && p.Category.Slug == "miels");

    private IQueryable<Product> Gifts => db.Products.AsNoTracking()
        .InRange(MarketingSeeder.GiftRangeSlug).Where(p => p.IsActive);

    private IQueryable<MediaAsset> Photos => db.MediaAssets.AsNoTracking()
        .Where(p => p.Status == MediaStatus.Published && p.Kind == MediaKind.Image);

    private async Task<MarketingIdeaContent> ExampleAsync(CancellationToken ct)
    {
        var photo = await Photos.OrderBy(p => p.SortOrder).Select(p => (int?)p.Id).FirstOrDefaultAsync(ct);
        var content = new MarketingIdeaContent();
        switch (idea)
        {
            case MarketingIdea.Tasting:
                content.Body = Pick("Plutôt doux et floral, ou corsé et boisé ? Comparez nos miels.", "Mild and floral, or bold and woody? Compare our honeys.");
                var honeys = await Honeys.OrderBy(p => p.Name).Select(p => p.Id).Take(2).ToListAsync(ct);
                content.Rows = honeys.Select((id, i) => i == 0
                    ? new MarketingIdeaRow
                    {
                        ProductId = id, Label = Pick("Doux", "Mild"), Texture = Pick("Crémeux", "Creamy"),
                        TastingNotes = Pick("Notes florales", "Floral notes"), Description = Pick("Une tartine de pain frais", "Fresh bread")
                    }
                    : new MarketingIdeaRow
                    {
                        ProductId = id, Label = Pick("Corsé", "Bold"), Texture = Pick("Liquide", "Runny"),
                        TastingNotes = Pick("Notes boisées", "Woody notes"), Description = Pick("Un fromage affiné", "Aged cheese")
                    }).ToList();
                break;
            case MarketingIdea.HomeLinks:
                content.Body = Pick("Trois façons de découvrir les miels et le rucher.", "Three ways to discover our honeys and apiary.");
                break;
            case MarketingIdea.Harvest:
                content.ProductId = await Honeys.Where(p => p.Variants.Any(v => v.IsActive && v.Stock > 0))
                    .Select(p => (int?)p.Id).FirstOrDefaultAsync(ct);
                content.MediaId = photo;
                content.HarvestMonth = $"{DateTime.Today.Year}-06";
                content.Body = Pick("Un miel aux notes florales, récolté au fil des beaux jours.", "A floral honey harvested during the sunny days.");
                break;
            case MarketingIdea.Gifts:
                var gift = await Gifts.OrderBy(p => p.Name).Select(p => (int?)p.Id).FirstOrDefaultAsync(ct);
                content.Rows =
                [
                    new() { Label = Pick("Dire merci", "Say thank you"), Description = Pick("Une attention à partager.", "A little treat to share."), ProductId = gift },
                    new() { Label = Pick("Faire découvrir le rucher", "Introduce someone to the apiary") }
                ];
                break;
            case MarketingIdea.Sponsorship:
                content.MediaId = photo;
                content.Body = Pick("Un certificat, des pots et des nouvelles du rucher : voici ce que la personne recevra.", "A certificate, jars and apiary news: here is what your recipient gets.");
                break;
            case MarketingIdea.Event:
                content.MediaId = photo;
                content.Body = Pick("Des petits pots de miel avec une étiquette à votre image, pour remercier vos invités.", "Little honey jars with your own label to thank your guests.");
                break;
            case MarketingIdea.FamilyVisit:
                content.Body = Pick("Dès 6 ans, comptez une heure. En cas de pluie, la visite est reportée.", "From age 6, allow one hour. In case of rain, the visit is rescheduled.");
                break;
            case MarketingIdea.Newsletter:
                content.Title = Pick("La lettre du rucher", "News from the apiary");
                content.Body = Pick("Les nouvelles des récoltes, nos prochains marchés et une idée pour savourer votre miel.", "Harvest news, upcoming markets and an idea for enjoying your honey.");
                break;
        }
        return content;
    }

    private async Task<List<ImpactCondition>> ConditionsAsync(MarketingIdeaContent c, CancellationToken ct)
    {
        var rows = c.Rows.Take(MarketingIdeas.RowCount(idea)).ToList();
        var text = new ImpactCondition("texte", c.Body is not null, Pick("Un texte de présentation", "An introductory text"));
        async Task<ImpactCondition> Photo() => new("photo", await Photos.AnyAsync(p => p.Id == c.MediaId, ct),
            Pick("Une photo publiée choisie", "A published photo selected"));

        switch (idea)
        {
            case MarketingIdea.Tasting:
                var ids = rows.Where(r => r.HasTastingDetails).Select(r => r.ProductId).ToList();
                var described = await Honeys.CountAsync(p => ids.Contains(p.Id), ct);
                return
                [
                    new("fiche", described >= 1, Pick("Un miel choisi avec au moins un repère (pour la fiche du miel)", "One honey with at least one note (for its page)")),
                    new("catalogue", described >= 2, Pick("Deux miels décrits (pour le comparatif du catalogue)", "Two honeys described (for the catalogue comparison)"))
                ];
            case MarketingIdea.Harvest:
                var inStock = await Honeys.AnyAsync(p => p.Id == c.ProductId && p.Variants.Any(v => v.IsActive && v.Stock > 0), ct);
                return
                [
                    new("miel", inStock, Pick("Un miel choisi, avec au moins un pot en stock", "A honey with at least one jar in stock")),
                    await Photo(),
                    new("mois", DateOnly.TryParseExact(c.HarvestMonth + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
                        Pick("Le mois de récolte", "The harvest month")),
                    text
                ];
            case MarketingIdea.Gifts:
                var products = await Gifts.Select(p => p.Id).ToListAsync(ct);
                return [new("occasion", rows.Any(r => r.Label is not null && (r.ProductId is null || products.Contains(r.ProductId.Value))),
                    Pick("Au moins une occasion nommée", "At least one named occasion"))];
            case MarketingIdea.NextMarket:
                var markets = await db.MarketEvents.AsNoTracking().Where(e => e.IsVisible).ToListAsync(ct);
                return [new("marche", MarketSchedule.Upcoming(markets, DateTime.Now).Any(),
                    Pick("Un marché à venir, visible dans l’agenda", "An upcoming market visible in the calendar"))];
            case MarketingIdea.Event:
                return [await Photo(), text];
            case MarketingIdea.Sponsorship or MarketingIdea.FamilyVisit:
                return [text];
            case MarketingIdea.Newsletter:
                return [new("inscription", (await NewsletterConfig.LoadAsync(db)).Enabled,
                    Pick("Les inscriptions à la newsletter ouvertes (réglages Newsletter)", "Newsletter signup enabled (Newsletter settings)"))];
            case MarketingIdea.ProductQr:
                return [new("adresse", MarketingIdeas.NormalizePublicOrigin(c.PublicOrigin) is not null,
                    Pick("L’adresse publique du site (https://…)", "The public site address (https://…)"))];
            default:
                return [];
        }
    }

    private async Task<List<ImpactZone>> ZonesAsync(
        MarketingIdeaContent content, string view, List<ImpactCondition> conditions, CancellationToken ct)
    {
        ImpactZone Zone(string page, string explanation, string selector, string pageName, object? route = null,
            bool edits = false, params string[] needs) => new(
                page, explanation, selector, edits,
                PageUrl(pageName, route, MarketingPreview.Without), PageUrl(pageName, route, view),
                conditions.Where(c => !c.Done && needs.Contains(c.Id)).Select(c => c.Text).ToList());

        switch (idea)
        {
            case MarketingIdea.Tasting:
                var zones = new List<ImpactZone>();
                var ids = content.Rows.Where(r => r.HasTastingDetails).Select(r => r.ProductId).ToList();
                var slug = await Honeys.OrderByDescending(p => ids.Contains(p.Id)).ThenBy(p => p.Name)
                    .Select(p => new { p.Slug, p.Name, p.NameEn }).FirstOrDefaultAsync(ct);
                if (slug is not null)
                    zones.Add(Zone(Pick($"Fiche produit « {slug.Name} »", $"Product page “{Pick(slug.Name, slug.NameEn)}”"),
                        Pick("Un encadré « À la dégustation » s’ajoute sous les formats. Le visiteur sait quel goût attendre avant d’acheter.",
                            "A “Tasting profile” box is added below the jar sizes, so visitors know what to expect before buying."),
                        ".gb-honey-tasting", "/Produits/Detail", new { slug = slug.Slug }, needs: "fiche"));
                zones.Add(Zone(Pick("Page « Nos miels » (catalogue)", "“Our honeys” page (catalogue)"),
                    Pick("Sous la liste des miels, un comparatif s’ajoute. Le visiteur compare et clique sur le miel qui lui convient.",
                        "A comparison is added below the honey list, so visitors can compare and pick the one that suits them."),
                    "#idee-tasting", "/Produits/Index", new { gamme = "miels" }, needs: "catalogue"));
                return zones;
            case MarketingIdea.HomeLinks:
                return [Zone(Pick("Page d’accueil", "Home page"),
                    Pick("Trois gros boutons apparaissent en haut de l’accueil : le visiteur va directement vers un miel, un marché ou un cadeau.",
                        "Three large buttons appear near the top of the home page, leading straight to honey, markets or gifts."),
                    "#idee-homelinks", "/Index")];
            case MarketingIdea.Harvest:
                return [Zone(Pick("Page d’accueil", "Home page"),
                    Pick("Un bloc « récolte du moment » s’ajoute avec votre photo, votre texte et un bouton vers le miel.",
                        "A “latest harvest” block is added with your photo, text and a button to the honey."),
                    "#idee-harvest", "/Index", needs: ["miel", "photo"])];
            case MarketingIdea.Gifts:
                return [Zone(Pick("Page « Idées cadeaux »", "“Gift ideas” page"),
                    Pick("Sous les produits, des cartes par occasion aident le visiteur à choisir un cadeau.",
                        "Cards sorted by occasion are added below the products to help visitors choose a gift."),
                    "#idee-gifts", "/Produits/Index", new { gamme = MarketingSeeder.GiftRangeSlug }, needs: "occasion")];
            case MarketingIdea.NextMarket:
                return [Zone(Pick("Page « Où nous trouver »", "“Where to find us” page"),
                    Pick("Un encadré en haut de page annonce la date, l’heure et le lieu du prochain marché.",
                        "A box at the top announces the date, time and place of the next market."),
                    "#idee-nextmarket", "/OuNousTrouver", needs: "marche")];
            case MarketingIdea.Sponsorship:
                return [Zone(Pick("Page « Parrainage »", "“Sponsorship” page"),
                    Pick("Une présentation de ce que reçoit la personne s’ajoute avant les formules.",
                        "A description of what the recipient gets is added before the plans."),
                    "#idee-sponsorship", "/Parrainage")];
            case MarketingIdea.Event:
                return [Zone(Pick("Page « Prestations »", "“Services” page"),
                    Pick("Votre réalisation en photo s’ajoute avec un bouton « Demander un devis ».",
                        "Your example photo is added with a “Request a quote” button."),
                    "#idee-event", "/Prestations", needs: "photo")];
            case MarketingIdea.FamilyVisit:
                return [Zone(Pick("Page « Animations »", "“Workshops” page"),
                    Pick("Un encadré répond aux questions des familles avant la liste des animations.",
                        "A box answers families’ questions before the list of workshops."),
                    "#idee-familyvisit", "/Animations")];
            case MarketingIdea.Newsletter:
                return
                [
                    Zone(Pick("Bas de toutes les pages", "Bottom of every page"),
                        Pick("Le titre et le texte d’inscription changent. Le formulaire reste le même.",
                            "The signup title and copy change. The form stays the same."),
                        ".gb-newsletter", "/Index", edits: true, needs: "inscription"),
                    Zone(Pick("Page « Newsletter »", "“Newsletter” page"),
                        Pick("Le même nouveau titre et le même texte s’affichent sur la page d’inscription.",
                            "The same new title and copy appear on the signup page."),
                        ".gb-newsletter-page", "/Newsletter", edits: true, needs: "inscription")
                ];
            default:
                return [];
        }
    }

    private async Task<ImpactQr?> QrAsync(MarketingIdeaContent draft, CancellationToken ct)
    {
        var product = await Honeys.Include(p => p.MainMedia).OrderBy(p => p.Name).FirstOrDefaultAsync(ct);
        if (product is null) return null;

        var origin = MarketingIdeas.NormalizePublicOrigin(draft.PublicOrigin) ?? "https://www.exemple.fr";
        var target = origin + url.Page("/Produits/Detail", new { area = "", slug = product.Slug });
        using var data = QRCodeGenerator.GenerateQrCode(target, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        return new ImpactQr(Pick(product.Name, product.NameEn), product.MainMedia,
            "data:image/png;base64," + Convert.ToBase64String(qr.GetGraphic(6)), target,
            url.Page("/Produits/Detail", new { area = "", slug = product.Slug, culture = CultureInfo.CurrentUICulture.Name })!);
    }

    private string PageUrl(string page, object? route, string view)
    {
        var values = new RouteValueDictionary(route)
        {
            ["area"] = "",
            ["culture"] = CultureInfo.CurrentUICulture.Name,
            ["gbApercu"] = idea.ToString(),
            ["gbVue"] = view
        };
        return url.Page(page, values)!;
    }

    private string Unchanged() => idea switch
    {
        MarketingIdea.Tasting => Pick("les prix, le stock, le panier et les autres produits.", "prices, stock, basket and other products."),
        MarketingIdea.HomeLinks => Pick("le menu principal et le reste de l’accueil.", "the main menu and the rest of the home page."),
        MarketingIdea.Harvest => Pick("le prix et le stock du miel, le reste de l’accueil.", "honey price and stock, and the rest of the home page."),
        MarketingIdea.Gifts => Pick("les produits et leurs prix.", "products and prices."),
        MarketingIdea.NextMarket => Pick("votre agenda : rien à saisir en plus.", "your calendar: nothing else to enter."),
        MarketingIdea.Sponsorship => Pick("les formules de parrainage et leurs prix.", "sponsorship plans and prices."),
        MarketingIdea.Event => Pick("vos prestations existantes.", "your existing services."),
        MarketingIdea.FamilyVisit => Pick("les créneaux et les réservations.", "time slots and bookings."),
        MarketingIdea.Newsletter => Pick("la liste des abonnés et les e-mails envoyés.", "your subscriber list and sent emails."),
        _ => Pick("aucune page du site n’est modifiée.", "no website page is changed.")
    };
}
