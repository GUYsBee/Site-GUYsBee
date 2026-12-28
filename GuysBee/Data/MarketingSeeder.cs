using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Data;

/// <summary>
/// Contenus de mise en avant ajoutés une seule fois (cartes d'accueil, blocs, bandeaux de saison, menu).
/// Tout reste modifiable dans le back-office ; aucun avis client ni offre fictive n'est créé.
/// </summary>
public static class MarketingSeeder
{
    public const string GiftRangeSlug = "idees-cadeaux";
    public const string BundleRangeSlug = "coffrets";

    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedHighlightsAsync(db);
        await SeedGiftRangeAsync(db);
        await SeedBundleRangeAsync(db);
        await db.SaveChangesAsync();
        await SeedHomeBlocksAsync(db);
        await SeedSeasonalMessagesAsync(db);
        await SeedFaqAsync(db);
        await SeedStoryAsync(db);
        await SeedProductPhotosAsync(db);
        await ReorganizeMenuAsync(db);
    }

    private static async Task<int?> PhotoAsync(AppDbContext db, string baseName) =>
        await db.MediaAssets.Where(m => m.BaseName == baseName && m.Status == MediaStatus.Published)
            .Select(m => (int?)m.Id).FirstOrDefaultAsync();

    private static async Task SeedHighlightsAsync(AppDbContext db)
    {
        if (await db.HomeHighlights.AnyAsync()) return;
        db.HomeHighlights.AddRange(
            new HomeHighlight
            {
                Title = "Parrainez une ruche", TitleEn = "Sponsor a hive",
                Text = "Votre prénom sur une ruche, des nouvelles de la colonie et un peu de son miel.",
                TextEn = "Your name on a hive, news from the colony and a taste of its honey.",
                ButtonLabel = "Choisir ma formule", ButtonLabelEn = "See the plans", Url = "/Parrainage",
                MediaId = await PhotoAsync(db, "m-23e567438e00"), SortOrder = 1
            },
            new HomeHighlight
            {
                Title = "Visitez le rucher", TitleEn = "Visit the apiary",
                Text = "Ouvrez une ruche à nos côtés ou découvrez l’apiculture en famille et en groupe.",
                TextEn = "Open a hive with us, or discover beekeeping with your family or group.",
                ButtonLabel = "Voir les dates", ButtonLabelEn = "See the dates", Url = "/Animations",
                MediaId = await PhotoAsync(db, "m-14dacf0637d9"), SortOrder = 2
            },
            new HomeHighlight
            {
                Title = "Mariages, baptêmes et fêtes", TitleEn = "Weddings and celebrations",
                Text = "De petits pots de miel personnalisés à offrir à vos invités.",
                TextEn = "Small personalised jars of honey for your guests.",
                ButtonLabel = "Parler de votre projet", ButtonLabelEn = "Tell us about your plans", Url = "/Prestations",
                MediaId = await PhotoAsync(db, "m-adb5d8c61053"), SortOrder = 3
            });
    }

    private static async Task SeedGiftRangeAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync(c => c.Slug == GiftRangeSlug)) return;
        var order = (await db.Categories.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
        db.Categories.Add(new Category
        {
            Name = "Idées cadeaux", NameEn = "Gift ideas", Slug = GiftRangeSlug, MenuLabel = "Idées cadeaux", MenuLabelEn = "Gift ideas",
            Description = "Coffrets, trios découverte et petites attentions à offrir.",
            DescriptionEn = "Gift sets, tasting trios and little treats.", SortOrder = order
        });
    }

    public static async Task SeedBundleRangeAsync(AppDbContext db)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Slug == BundleRangeSlug);
        if (category is null)
        {
            var order = (await db.Categories.MaxAsync(c => (int?)c.SortOrder) ?? 0) + 1;
            category = new Category
            {
                Name = "Coffrets", NameEn = "Gift boxes", Slug = BundleRangeSlug,
                MenuLabel = "Coffrets", MenuLabelEn = "Gift boxes",
                Description = "Des associations prêtes à offrir ou à partager, composées avec les produits de la ruche.",
                DescriptionEn = "Ready-to-give assortments, composed with products from the hive.",
                SortOrder = order
            };
            db.Categories.Add(category);
        }

        foreach (var product in await db.Products.Where(p => p.IsBundle && p.CategoryId != category.Id).ToListAsync())
            product.Category = category;
    }

    private static async Task SeedHomeBlocksAsync(AppDbContext db)
    {
        var blocks = await db.HomeSections.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync();

        HomeSection? Create(string kind, string title, string titleEn, string subtitle, string subtitleEn, string? buttonUrl = null)
        {
            if (kind != "ProduitsDeSaison" && blocks.Any(b => b.Kind == kind)) return null;
            var block = new HomeSection
            {
                Kind = kind, Title = title, TitleEn = titleEn, Subtitle = subtitle, SubtitleEn = subtitleEn,
                ButtonUrl = buttonUrl, IsVisible = true
            };
            db.HomeSections.Add(block);
            return block;
        }

        void Insert(int index, HomeSection? block)
        {
            if (block is not null) blocks.Insert(Math.Clamp(index, 0, blocks.Count), block);
        }

        int After(string kind) => blocks.FindIndex(b => b.Kind == kind) + 1;
        int Before(string kind) => blocks.FindIndex(b => b.Kind == kind) is var i and >= 0 ? i : blocks.Count;

        Insert(After("Hero"), Create("Cartes", "Vivez la ruche avec nous", "Come and share life at the hive",
            "Parrainer, visiter ou offrir : trois façons de partager la saison.", "Sponsor, visit or give: three ways to share the season."));
        Insert(After("Cartes"), Create("Offre", "L’offre du moment", "Offer of the moment",
            "Des prix doux selon la saison, dans la limite des stocks.", "Seasonal prices, while stocks last."));

        if (!blocks.Any(b => b.Kind == "ProduitsDeSaison" && (b.ButtonUrl ?? "").Contains(GiftRangeSlug)))
        {
            var gifts = Create("ProduitsDeSaison", "Idées cadeaux", "Gift ideas", "", "", "/Produits?gamme=" + GiftRangeSlug);
            if (gifts is not null) (gifts.ButtonLabel, gifts.ButtonLabelEn) = ("Voir les idées cadeaux", "See gift ideas");
            var products = blocks.FindIndex(b => b.Kind == "ProduitsDeSaison");
            Insert(products >= 0 ? products + 1 : blocks.Count, gifts);
        }

        Insert(Before("Calendrier"), Create("Marche", "Retrouvez-nous cette semaine", "Meet us this week",
            "Venez goûter avant de choisir.", "Come and taste before you choose."));
        Insert(Before("Equipe"), Create("Avis", "Ils ont goûté", "What our customers say", "", ""));
        Insert(Before("Equipe"), Create("Actualites", "Des nouvelles du rucher", "News from the apiary", "", ""));

        for (var i = 0; i < blocks.Count; i++) blocks[i].SortOrder = i + 1;
    }

    private static async Task SeedSeasonalMessagesAsync(AppDbContext db)
    {
        if (await db.SeasonalMessages.AnyAsync()) return;
        db.SeasonalMessages.AddRange(
            new SeasonalMessage
            {
                Title = "Idée cadeau", TitleEn = "Gift idea",
                Message = "Offrez 12 mois avec les abeilles : parrainez une ruche.", MessageEn = "Give 12 months with the bees: sponsor a hive.",
                LinkUrl = "/Parrainage", LinkLabel = "Découvrir", LinkLabelEn = "Discover",
                StartMonth = 1, StartDay = 1, EndMonth = 2, EndDay = 29
            },
            new SeasonalMessage
            {
                Title = "Mariages et baptêmes", TitleEn = "Weddings and christenings",
                Message = "Des petits pots de miel pour vos invités : pensez-y dès maintenant.", MessageEn = "Little jars of honey for your guests: plan ahead.",
                LinkUrl = "/Prestations", LinkLabel = "En parler", LinkLabelEn = "Get in touch",
                StartMonth = 3, StartDay = 1, EndMonth = 5, EndDay = 31
            },
            new SeasonalMessage
            {
                Title = "Au rucher", TitleEn = "At the apiary",
                Message = "Les abeilles sont en pleine saison : venez les découvrir.", MessageEn = "The bees are busy: come and meet them.",
                LinkUrl = "/Animations", LinkLabel = "Voir les dates", LinkLabelEn = "See the dates",
                StartMonth = 6, StartDay = 1, EndMonth = 8, EndDay = 31
            },
            new SeasonalMessage
            {
                Title = "Sur les marchés", TitleEn = "At the markets",
                Message = "C’est la rentrée : faites le plein de miel sur nos marchés.", MessageEn = "Back to school: stock up on honey at our markets.",
                LinkUrl = "/OuNousTrouver", LinkLabel = "Nous trouver", LinkLabelEn = "Find us",
                StartMonth = 9, StartDay = 1, EndMonth = 10, EndDay = 31
            },
            new SeasonalMessage
            {
                Title = "Fêtes de fin d’année", TitleEn = "Festive season",
                Message = "Du miel et des ruches à offrir pour les fêtes.", MessageEn = "Honey and hives to give this festive season.",
                LinkUrl = "/Produits", LinkLabel = "Voir les miels", LinkLabelEn = "See our honey",
                StartMonth = 11, StartDay = 1, EndMonth = 12, EndDay = 31
            });
    }

    private static async Task SeedFaqAsync(AppDbContext db)
    {
        (string Q, string Qen, string A, string Aen)[] items =
        [
            ("Où acheter votre miel ?", "Where can I buy your honey?",
                "<p>Sur nos marchés, dans les commerces partenaires et, selon les stocks, en ligne. La liste est à jour sur la page <a href=\"/OuNousTrouver\">Où nous trouver</a>.</p>",
                "<p>At our markets, in partner shops and, stock permitting, online. See <a href=\"/OuNousTrouver\">Where to find us</a>.</p>"),
            ("Proposez-vous des petits pots pour un mariage ou un baptême ?", "Do you make small jars for weddings or christenings?",
                "<p>Oui. Racontez-nous votre événement depuis la page <a href=\"/Prestations\">Mariages et événements</a>.</p>",
                "<p>Yes. Tell us about your event on the <a href=\"/Prestations\">Weddings and events</a> page.</p>"),
            ("Puis-je offrir un parrainage de ruche ?", "Can I give a hive sponsorship as a gift?",
                "<p>Oui. <a href=\"/Contact\">Écrivez-nous</a> en précisant qu’il s’agit d’un cadeau : nous voyons ensemble les détails.</p>",
                "<p>Yes. <a href=\"/Contact\">Write to us</a>, saying it is a gift, and we will arrange the details.</p>"),
            ("Le miel convient-il aux jeunes enfants ?", "Is honey suitable for young children?",
                "<p>Le miel ne doit pas être donné aux enfants de moins d’un an.</p>",
                "<p>Honey should not be given to children under one year old.</p>")
        ];
        var existing = await db.FaqItems.Select(f => f.Question).ToListAsync();
        var order = await db.FaqItems.MaxAsync(f => (int?)f.SortOrder) ?? 0;
        foreach (var (q, qen, a, aen) in items.Where(i => !existing.Contains(i.Q)))
            db.FaqItems.Add(new FaqItem { Question = q, QuestionEn = qen, AnswerHtml = a, AnswerHtmlEn = aen, SortOrder = ++order });

        (string Q, string Qen, string Aen)[] original =
        [
            ("Mon miel est devenu dur, est-il abîmé ?", "My honey has set hard. Has it gone off?",
                "<p>No. Crystallisation is natural. To soften it, place the jar in a warm water bath (below 40 °C).</p>"),
            ("Comment conserver le miel ?", "How should I store honey?",
                "<p>Away from light and heat, with the lid closed, at room temperature.</p>"),
            ("Pouvez-vous m'expédier ma commande ?", "Can you post my order?",
                "<p>The available delivery options are shown when you order.</p>")
        ];
        foreach (var faq in await db.FaqItems.ToListAsync())
        {
            var match = original.FirstOrDefault(o => o.Q == faq.Question);
            if (match.Q is null || !string.IsNullOrWhiteSpace(faq.QuestionEn)) continue;
            faq.QuestionEn = match.Qen;
            faq.AnswerHtmlEn = match.Aen;
        }
    }

    /// <summary>Remplace le texte d'attente de « L'exploitation » par une base factuelle, seulement s'il n'a pas été modifié.</summary>
    private static async Task SeedStoryAsync(AppDbContext db)
    {
        var page = await db.ContentPages.FirstOrDefaultAsync(p => p.Key == "histoire");
        if (page is null || !page.BodyHtml.Contains("Ici, l'apiculteur racontera son histoire")) return;
        page.BodyHtml =
            "<p>À Saint-Julien-sur-Bibost, dans les monts du Lyonnais, GUY's Bee veille sur ses abeilles de la fleur au pot.</p>"
            + "<h2>Au fil des saisons</h2>"
            + "<p>Au printemps, les colonies reprennent leur activité ; l’été vient le temps des récoltes ; en hiver, les abeilles se resserrent et nous les laissons au calme. "
            + "Suivez le détail dans <a href=\"/Calendrier\">la ruche au fil des saisons</a>.</p>"
            + "<h2>Nos miels</h2>"
            + "<p>Miel de printemps, d’acacia, de montagne ou de fleurs sauvages : chaque récolte a son goût. <a href=\"/Produits\">Les découvrir</a>.</p>"
            + "<h2>Venir à notre rencontre</h2>"
            + "<p>Retrouvez-nous <a href=\"/OuNousTrouver\">sur les marchés et chez nos partenaires</a>, ou venez <a href=\"/Animations\">au rucher</a>.</p>";
        page.BodyHtmlEn ??=
            "<p>In Saint-Julien-sur-Bibost, in the Monts du Lyonnais, GUY's Bee cares for its bees from flower to jar.</p>"
            + "<p>Follow <a href=\"/Calendrier\">the hive through the seasons</a>, discover <a href=\"/Produits\">our honeys</a> or <a href=\"/OuNousTrouver\">come and meet us</a>.</p>";
        page.UpdatedUtc = DateTime.UtcNow;
    }

    private static async Task SeedProductPhotosAsync(AppDbContext db)
    {
        (string Slug, string BaseName)[] photos =
        [
            ("miel-de-printemps", "m-fdf090cf4efd"),
            ("miel-d-acacia", "m-05663ad2be62"),
            ("miel-de-fleurs-sauvages", "m-adb5d8c61053")
        ];
        foreach (var (slug, baseName) in photos)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Slug == slug && p.MainMediaId == null);
            if (product is not null) product.MainMediaId = await PhotoAsync(db, baseName);
        }
    }

    /// <summary>Regroupe parrainage, visites et événements sous « Vivre la ruche » et ajoute Actualités et FAQ.</summary>
    private static async Task ReorganizeMenuAsync(AppDbContext db)
    {
        var menu = await db.MenuItems.Where(m => !m.IsFooter).ToListAsync();
        bool Opens(MenuItem m, string url) => string.Equals(m.Url.TrimEnd('/'), url, StringComparison.OrdinalIgnoreCase);
        var top = menu.Where(m => m.ParentId is null && m.IsVisible).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();

        string[] experience = ["/Parrainage", "/Animations", "/Prestations"];
        var grouped = experience.Select(url => top.FirstOrDefault(m => Opens(m, url)) ?? menu.FirstOrDefault(m => Opens(m, url)))
            .OfType<MenuItem>().ToList();
        MenuItem? group = null;
        if (grouped.Count > 1)
        {
            group = new MenuItem { Label = "Vivre la ruche", LabelEn = "Experience the hive", Url = grouped[0].Url, IsVisible = true };
            db.MenuItems.Add(group);
            await db.SaveChangesAsync();
            var rank = 1;
            foreach (var item in grouped)
            {
                item.ParentId = group.Id;
                item.SortOrder = rank++;
                item.IsVisible = true;
                if (item.Label == "Prestations") { item.Label = "Mariages et événements"; item.LabelEn = "Weddings and events"; }
                if (item.Label == "Animations") { item.Label = "Visites et animations"; item.LabelEn = "Visits and workshops"; }
            }
            foreach (var duplicate in menu.Where(m => !grouped.Contains(m) && experience.Any(url => Opens(m, url))))
                duplicate.IsVisible = false;
        }

        var discover = top.FirstOrDefault(m => m.Label == "Découvrir" && m.Id != group?.Id);
        if (discover is not null)
        {
            var order = menu.Where(m => m.ParentId == discover.Id).Select(m => (int?)m.SortOrder).Max() ?? 0;
            if (!menu.Any(m => Opens(m, "/Actualites")))
                db.MenuItems.Add(new MenuItem { Label = "Actualités", LabelEn = "News", Url = "/Actualites", ParentId = discover.Id, SortOrder = ++order });
            if (!menu.Any(m => Opens(m, "/Faq")))
                db.MenuItems.Add(new MenuItem { Label = "Questions fréquentes", LabelEn = "FAQ", Url = "/Faq", ParentId = discover.Id, SortOrder = ++order });
        }

        // Ordre d'affichage : la boutique, puis l'expérience, puis le reste dans l'ordre existant.
        var products = Components.MenuViewComponent.FindProductsRoot(top);
        var ordered = new List<MenuItem>();
        if (products is not null) ordered.Add(products);
        if (group is not null) ordered.Add(group);
        ordered.AddRange(top.Where(m => m.ParentId is null && !ordered.Contains(m) && !Opens(m, "/Promotions"))
            .OrderBy(m => Opens(m, "/OuNousTrouver") ? 0 : 1).ThenBy(m => m.SortOrder));
        ordered.AddRange(top.Where(m => m.ParentId is null && Opens(m, "/Promotions")));
        for (var i = 0; i < ordered.Count; i++) ordered[i].SortOrder = i + 1;
    }
}
