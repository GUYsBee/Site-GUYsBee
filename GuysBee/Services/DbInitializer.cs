using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public static class DbInitializer
{
    public const string AdminRole = "Admin";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Tant qu'aucune migration n'existe, on crée le schéma directement.
        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
            await AddColumnIfMissingAsync(db, "MediaAssets", "ShowInHero", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "MenuItems", "ParentId", "INTEGER NULL");
            await AddColumnIfMissingAsync(db, "Categories", "MenuLabel", "TEXT NULL");
            foreach (var col in new[] { "UserId", "BillingName", "BillingAddressLine", "BillingPostalCode", "BillingCity", "RelayPointLabel", "TrackingNumber" })
                await AddColumnIfMissingAsync(db, "Orders", col, "TEXT NULL");
            await AddColumnIfMissingAsync(db, "Orders", "LoyaltyCycle", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "Orders", "CompletesLoyaltyCycle", "INTEGER NOT NULL DEFAULT 0");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS CustomerProfiles (Id INTEGER NOT NULL CONSTRAINT PK_CustomerProfiles PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, FirstName TEXT NOT NULL, LastName TEXT NOT NULL, Phone TEXT NULL, AddressLine TEXT NULL, PostalCode TEXT NULL, City TEXT NULL, Country TEXT NOT NULL, BillingSameAsDelivery INTEGER NOT NULL, BillingName TEXT NULL, BillingAddressLine TEXT NULL, BillingPostalCode TEXT NULL, BillingCity TEXT NULL, UpdatedUtc TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_CustomerProfiles_UserId ON CustomerProfiles (UserId)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS MarketEvents (Id INTEGER NOT NULL CONSTRAINT PK_MarketEvents PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, EventDate TEXT NOT NULL, Hours TEXT NULL, Place TEXT NULL, Details TEXT NULL, IsVisible INTEGER NOT NULL)");
            await AddColumnIfMissingAsync(db, "MarketEvents", "WeekDay", "INTEGER NOT NULL DEFAULT 6");
            await AddColumnIfMissingAsync(db, "MarketEvents", "MapUrl", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "DaysMask", "INTEGER NOT NULL DEFAULT 0");
            await db.Database.ExecuteSqlRawAsync("UPDATE MarketEvents SET DaysMask = (1 << ((WeekDay + 6) % 7)) WHERE DaysMask = 0");
            await AddColumnIfMissingAsync(db, "SalePoints", "MapUrl", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "PhotoBaseName", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "PhotoBaseName", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Details", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Latitude", "REAL NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Longitude", "REAL NULL");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Prestations (Id INTEGER NOT NULL CONSTRAINT PK_Prestations PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, Description TEXT NOT NULL, PriceInfo TEXT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS SponsorshipPlans (Id INTEGER NOT NULL CONSTRAINT PK_SponsorshipPlans PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameEn TEXT NULL, Subtitle TEXT NOT NULL, SubtitleEn TEXT NULL, Description TEXT NOT NULL, DescriptionEn TEXT NULL, MonthlyPrice TEXT NOT NULL, YearlyPrice TEXT NULL, Benefits TEXT NOT NULL, BenefitsEn TEXT NULL, MediaId INTEGER NULL, IsFeatured INTEGER NOT NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_SponsorshipPlans_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Workshops (Id INTEGER NOT NULL CONSTRAINT PK_Workshops PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameEn TEXT NULL, Description TEXT NOT NULL, DescriptionEn TEXT NULL, Conditions TEXT NOT NULL, ConditionsEn TEXT NULL, RequiresSuit INTEGER NOT NULL, Price TEXT NOT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_Workshops_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS WorkshopSessions (Id INTEGER NOT NULL CONSTRAINT PK_WorkshopSessions PRIMARY KEY AUTOINCREMENT, WorkshopId INTEGER NOT NULL, StartsAt TEXT NOT NULL, DurationMinutes INTEGER NOT NULL, Capacity INTEGER NOT NULL, Location TEXT NULL, SpecificConditions TEXT NULL, IsVisible INTEGER NOT NULL, CONSTRAINT FK_WorkshopSessions_Workshops_WorkshopId FOREIGN KEY (WorkshopId) REFERENCES Workshops (Id) ON DELETE CASCADE)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS WorkshopBookings (Id INTEGER NOT NULL CONSTRAINT PK_WorkshopBookings PRIMARY KEY AUTOINCREMENT, WorkshopSessionId INTEGER NOT NULL, OrderId INTEGER NULL, OrderLineId INTEGER NULL, CustomerName TEXT NOT NULL, CustomerEmail TEXT NOT NULL, CustomerPhone TEXT NULL, Quantity INTEGER NOT NULL, Status INTEGER NOT NULL, CreatedUtc TEXT NOT NULL, CONSTRAINT FK_WorkshopBookings_WorkshopSessions_WorkshopSessionId FOREIGN KEY (WorkshopSessionId) REFERENCES WorkshopSessions (Id) ON DELETE CASCADE, CONSTRAINT FK_WorkshopBookings_Orders_OrderId FOREIGN KEY (OrderId) REFERENCES Orders (Id) ON DELETE SET NULL, CONSTRAINT FK_WorkshopBookings_OrderLines_OrderLineId FOREIGN KEY (OrderLineId) REFERENCES OrderLines (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopSessions_StartsAt ON WorkshopSessions (StartsAt)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopSessions_WorkshopId_StartsAt ON WorkshopSessions (WorkshopId, StartsAt)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopBookings_WorkshopSessionId_Status ON WorkshopBookings (WorkshopSessionId, Status)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopBookings_OrderId ON WorkshopBookings (OrderId)");
            await AddColumnIfMissingAsync(db, "OrderLines", "WorkshopSessionId", "INTEGER NULL");
            await AddColumnIfMissingAsync(db, "OrderLines", "SponsorshipPlanId", "INTEGER NULL");
            await AddColumnIfMissingAsync(db, "SponsorshipPlans", "IsOnlineEnabled", "INTEGER NOT NULL DEFAULT 1");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_OrderLines_SponsorshipPlanId ON OrderLines (SponsorshipPlanId)");
            await AddColumnIfMissingAsync(db, "MarketEvents", "Latitude", "REAL NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "Longitude", "REAL NULL");

            var englishColumns = new (string Table, string Column)[]
            {
                ("Categories", "NameEn"), ("Categories", "DescriptionEn"), ("Categories", "MenuLabelEn"),
                ("Products", "NameEn"), ("Products", "ShortDescriptionEn"), ("Products", "LongDescriptionEn"),
                ("Products", "OriginEn"), ("Products", "IngredientsEn"), ("Products", "LabelMentionsEn"), ("Products", "UsageTipsEn"),
                ("ProductVariants", "LabelEn"), ("MediaAssets", "CaptionEn"), ("MediaAssets", "AltTextEn"),
                ("SalePoints", "ScheduleEn"), ("SalePoints", "DetailsEn"),
                ("ContentPages", "TitleEn"), ("ContentPages", "BodyHtmlEn"), ("ContentPages", "MetaTitleEn"), ("ContentPages", "MetaDescriptionEn"),
                ("HomeSections", "TitleEn"), ("HomeSections", "SubtitleEn"), ("HomeSections", "BodyHtmlEn"), ("HomeSections", "ButtonLabelEn"),
                ("Prestations", "TitleEn"), ("Prestations", "DescriptionEn"), ("Prestations", "PriceInfoEn"),
                ("MenuItems", "LabelEn"),
                ("HiveCalendarEntries", "TitleEn"), ("HiveCalendarEntries", "WhatBeesDoEn"), ("HiveCalendarEntries", "WhatBeekeeperDoesEn")
            };
            foreach (var (table, column) in englishColumns)
                await AddColumnIfMissingAsync(db, table, column, "TEXT NULL");

            foreach (var column in new[] { "PromoPrice", "PromoStartsOn", "PromoEndsOn", "PromoLabel", "PromoLabelEn" })
                await AddColumnIfMissingAsync(db, "ProductVariants", column, "TEXT NULL");
            await AddColumnIfMissingAsync(db, "ProductVariants", "PromoStopAtStock", "INTEGER NULL");
            if (await AddColumnIfMissingAsync(db, "Workshops", "IsFamilyFriendly", "INTEGER NOT NULL DEFAULT 0"))
                await db.Database.ExecuteSqlRawAsync("UPDATE Workshops SET IsFamilyFriendly = 1 WHERE Name IN ('Visite au rucher avec ouverture d’une ruche', 'Présentation de l’apiculture en groupe')");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS TeamMembers (Id INTEGER NOT NULL CONSTRAINT PK_TeamMembers PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Role TEXT NOT NULL, RoleEn TEXT NULL, Bio TEXT NOT NULL, BioEn TEXT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_TeamMembers_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS NewsletterSubscribers (Id INTEGER NOT NULL CONSTRAINT PK_NewsletterSubscribers PRIMARY KEY AUTOINCREMENT, Email TEXT NOT NULL, Language TEXT NOT NULL, ConsentUtc TEXT NOT NULL, UnsubscribedUtc TEXT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_NewsletterSubscribers_Email ON NewsletterSubscribers (Email)");

            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS HomeHighlights (Id INTEGER NOT NULL CONSTRAINT PK_HomeHighlights PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, TitleEn TEXT NULL, Text TEXT NOT NULL, TextEn TEXT NULL, ButtonLabel TEXT NOT NULL, ButtonLabelEn TEXT NULL, Url TEXT NOT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_HomeHighlights_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Testimonials (Id INTEGER NOT NULL CONSTRAINT PK_Testimonials PRIMARY KEY AUTOINCREMENT, Author TEXT NOT NULL, Context TEXT NULL, Text TEXT NOT NULL, TextEn TEXT NULL, ProductId INTEGER NULL, HasConsent INTEGER NOT NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CreatedUtc TEXT NOT NULL, CONSTRAINT FK_Testimonials_Products_ProductId FOREIGN KEY (ProductId) REFERENCES Products (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS SeasonalMessages (Id INTEGER NOT NULL CONSTRAINT PK_SeasonalMessages PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, TitleEn TEXT NULL, Message TEXT NOT NULL, MessageEn TEXT NULL, LinkUrl TEXT NULL, LinkLabel TEXT NULL, LinkLabelEn TEXT NULL, StartMonth INTEGER NOT NULL, StartDay INTEGER NOT NULL, EndMonth INTEGER NOT NULL, EndDay INTEGER NOT NULL, IsActive INTEGER NOT NULL)");
            await AddColumnIfMissingAsync(db, "Products", "Badge", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "Products", "IsGiftIdea", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "Products", "IsBundle", "INTEGER NOT NULL DEFAULT 0");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS ProductBundleItems (Id INTEGER NOT NULL CONSTRAINT PK_ProductBundleItems PRIMARY KEY AUTOINCREMENT, BundleVariantId INTEGER NOT NULL, ComponentVariantId INTEGER NOT NULL, Quantity INTEGER NOT NULL DEFAULT 1, SortOrder INTEGER NOT NULL DEFAULT 0, CONSTRAINT FK_ProductBundleItems_ProductVariants_BundleVariantId FOREIGN KEY (BundleVariantId) REFERENCES ProductVariants (Id) ON DELETE CASCADE, CONSTRAINT FK_ProductBundleItems_ProductVariants_ComponentVariantId FOREIGN KEY (ComponentVariantId) REFERENCES ProductVariants (Id) ON DELETE RESTRICT)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_ProductBundleItems_ComponentVariantId ON ProductBundleItems (ComponentVariantId)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_ProductBundleItems_BundleVariantId_ComponentVariantId ON ProductBundleItems (BundleVariantId, ComponentVariantId)");
            foreach (var column in new[] { "TitleEn", "SummaryEn", "BodyEn" })
                await AddColumnIfMissingAsync(db, "Posts", column, "TEXT NULL");
            foreach (var column in new[] { "QuestionEn", "AnswerHtmlEn" })
                await AddColumnIfMissingAsync(db, "FaqItems", column, "TEXT NULL");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS GalleryPhotos (Id INTEGER NOT NULL CONSTRAINT PK_GalleryPhotos PRIMARY KEY AUTOINCREMENT, Owner INTEGER NOT NULL, OwnerId INTEGER NOT NULL, MediaId INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_GalleryPhotos_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE CASCADE)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_GalleryPhotos_MediaId ON GalleryPhotos (MediaId)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_GalleryPhotos_Owner_OwnerId_MediaId ON GalleryPhotos (Owner, OwnerId, MediaId)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS AccountingEntries (Id INTEGER NOT NULL CONSTRAINT PK_AccountingEntries PRIMARY KEY AUTOINCREMENT, Kind INTEGER NOT NULL, Date TEXT NOT NULL, Label TEXT NOT NULL, Category TEXT NOT NULL, Party TEXT NULL, PaymentMode INTEGER NOT NULL, Amount TEXT NOT NULL, ReceiptFile TEXT NULL, CreatedUtc TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Invoices (Id INTEGER NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY AUTOINCREMENT, Year INTEGER NOT NULL, Sequence INTEGER NOT NULL, Number TEXT NOT NULL, IssuedOn TEXT NOT NULL, SaleDate TEXT NOT NULL, CustomerName TEXT NOT NULL, CustomerAddress TEXT NOT NULL, CustomerEmail TEXT NULL, OrderId INTEGER NULL, AccountingEntryId INTEGER NULL, CreditedInvoiceId INTEGER NULL, CreditedNumber TEXT NULL, Total TEXT NOT NULL, VatExempt INTEGER NOT NULL, VatRate TEXT NOT NULL, SellerName TEXT NOT NULL, SellerAddress TEXT NOT NULL, SellerContact TEXT NULL, SellerSiret TEXT NOT NULL, SellerVatNumber TEXT NULL, PaymentTerms TEXT NULL, FooterNote TEXT NULL, CreatedUtc TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_Invoices_Year_Sequence ON Invoices (Year, Sequence)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS InvoiceLines (Id INTEGER NOT NULL CONSTRAINT PK_InvoiceLines PRIMARY KEY AUTOINCREMENT, InvoiceId INTEGER NOT NULL, Label TEXT NOT NULL, Quantity INTEGER NOT NULL, UnitPrice TEXT NOT NULL, CONSTRAINT FK_InvoiceLines_Invoices_InvoiceId FOREIGN KEY (InvoiceId) REFERENCES Invoices (Id) ON DELETE CASCADE)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_InvoiceLines_InvoiceId ON InvoiceLines (InvoiceId)");
            await AddColumnIfMissingAsync(db, "Invoices", "IsImported", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "Invoices", "FileName", "TEXT NULL");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS LoyaltyGifts (Id INTEGER NOT NULL CONSTRAINT PK_LoyaltyGifts PRIMARY KEY AUTOINCREMENT, MinAmount TEXT NOT NULL, MinPreviousOrders INTEGER NOT NULL, ProductVariantId INTEGER NULL, Name TEXT NOT NULL, NameEn TEXT NULL, MediaId INTEGER NULL, IsActive INTEGER NOT NULL, CONSTRAINT FK_LoyaltyGifts_ProductVariants_ProductVariantId FOREIGN KEY (ProductVariantId) REFERENCES ProductVariants (Id) ON DELETE SET NULL, CONSTRAINT FK_LoyaltyGifts_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_LoyaltyGifts_ProductVariantId ON LoyaltyGifts (ProductVariantId)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_LoyaltyGifts_MediaId ON LoyaltyGifts (MediaId)");
            await AddColumnIfMissingAsync(db, "LoyaltyGifts", "Scope", "INTEGER NOT NULL DEFAULT 0");
            if (await AddColumnIfMissingAsync(db, "OrderLines", "IsLoyaltyGift", "INTEGER NOT NULL DEFAULT 0"))
                await db.Database.ExecuteSqlRawAsync("UPDATE OrderLines SET IsLoyaltyGift = 1 WHERE CAST(UnitPrice AS REAL) = 0 AND (Label LIKE 'Cadeau fidélité : %' OR Label LIKE 'Loyalty gift: %')");
            await AddColumnIfMissingAsync(db, "OrderLines", "LoyaltyGiftId", "INTEGER NULL");
        }

        await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS FarmValues (Id INTEGER NOT NULL CONSTRAINT PK_FarmValues PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, TitleEn TEXT NULL, Text TEXT NOT NULL, TextEn TEXT NULL, Icon TEXT NOT NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL)");
        await DbSeeder.SeedAsync(db);
        var legacyEmail = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == "business.email" && s.Value == "GUYsBee@hotmail.com");
        if (legacyEmail is not null)
        {
            legacyEmail.Value = "contact@guysbee.com";
            await db.SaveChangesAsync();
        }
        await ContentSeeder.SeedAsync(db);
        await RunOnceAsync(db, "content.farmValues.v1", SeedFarmValuesAsync);
        await SeedSponsorshipAsync(db);
        await RunOnceAsync(db, "shop.sponsorshipOnlineDefault.v1", EnableSponsorshipOrderingAsync);
        await SeedWorkshopsAsync(db);
        await MigrateMenuHierarchyAsync(db);
        await MigratePublicNavigationAsync(db);
        await RunOnceAsync(db, "content.sponsorshipSample", AddSponsorshipSampleAsync);
        await RunOnceAsync(db, "content.teamBlock", AddTeamBlockAsync);
        await RunOnceAsync(db, "content.promotionsMenu", AddPromotionsMenuAsync);
        await RunOnceAsync(db, "content.marketing", MarketingSeeder.SeedAsync);
        await RunOnceAsync(db, "products.bundleRange.v1", MarketingSeeder.SeedBundleRangeAsync);
        // Les cadeaux créés avant les deux types retrouvent leur sens d'origine : un montant de commande.
        await RunOnceAsync(db, "loyalty.giftsToSingleOrder",
            d => d.LoyaltyGifts.ExecuteUpdateAsync(s => s.SetProperty(g => g.Scope, LoyaltyScope.SingleOrder)));
        await RunOnceAsync(db, "loyalty.repeatableCycles.v1", MarkCompletedLoyaltyCyclesAsync);
        await MigrateFooterNavigationAsync(db);
        await SeedAdminAsync(services, logger);
    }

    private static async Task SeedFarmValuesAsync(AppDbContext db)
    {
        if (await db.FarmValues.AnyAsync()) return;
        db.FarmValues.AddRange(
            new FarmValue
            {
                Title = "L'exigence", TitleEn = "High standards",
                Text = "Le souci du travail bien fait, jusque dans les moindres détails.",
                TextEn = "Care for a job well done, right down to the smallest detail.",
                Icon = "quality", SortOrder = 1
            },
            new FarmValue
            {
                Title = "L'authenticité", TitleEn = "Authenticity",
                Text = "Des produits sincères et un savoir-faire artisanal préservé.",
                TextEn = "Honest products and a preserved artisanal know-how.",
                Icon = "fingerprint", SortOrder = 2
            },
            new FarmValue
            {
                Title = "La transparence", TitleEn = "Transparency",
                Text = "Partager notre métier avec honnêteté et sans artifices.",
                TextEn = "Sharing our craft with honesty and without pretence.",
                Icon = "handshake", SortOrder = 3
            },
            new FarmValue
            {
                Title = "La proximité", TitleEn = "Local roots",
                Text = "Un ancrage local et une qualité qui reste accessible.",
                TextEn = "Strong local roots and quality that stays accessible.",
                Icon = "sprout", SortOrder = 4
            });
    }

    private static async Task RunOnceAsync(AppDbContext db, string key, Func<AppDbContext, Task> action)
    {
        if (await db.SiteSettings.AnyAsync(s => s.Key == key)) return;
        await action(db);
        db.SiteSettings.Add(new SiteSetting { Key = key, Value = "1" });
        await db.SaveChangesAsync();
    }

    private static async Task MarkCompletedLoyaltyCyclesAsync(AppDbContext db)
    {
        var finalAmount = (await db.LoyaltyGifts.AsNoTracking()
            .Where(g => g.Scope == LoyaltyScope.AllOrders)
            .Select(g => g.MinAmount)
            .ToListAsync()).DefaultIfEmpty(0m).Max();
        if (finalAmount <= 0) return;

        var finalGiftIds = await db.LoyaltyGifts.AsNoTracking()
            .Where(g => g.Scope == LoyaltyScope.AllOrders && g.MinAmount == finalAmount)
            .Select(g => g.Id).ToListAsync();
        var completedOrders = await db.Orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded
                && o.Lines.Any(line => line.LoyaltyGiftId != null && finalGiftIds.Contains(line.LoyaltyGiftId.Value)))
            .ToListAsync();
        foreach (var order in completedOrders) order.CompletesLoyaltyCycle = true;
    }

    private static async Task AddSponsorshipSampleAsync(AppDbContext db)
    {
        foreach (var plan in await db.SponsorshipPlans.ToListAsync())
        {
            plan.Benefits = WithSample(plan.Benefits, "chantillon", "Un petit échantillon de miel de la ruche");
            if (!string.IsNullOrWhiteSpace(plan.BenefitsEn))
                plan.BenefitsEn = WithSample(plan.BenefitsEn, "sample", "A small sample of honey from the hive");
        }
    }

    private static async Task EnableSponsorshipOrderingAsync(AppDbContext db)
    {
        foreach (var plan in await db.SponsorshipPlans.Where(p => p.IsVisible).ToListAsync())
            plan.IsOnlineEnabled = true;
    }

    // L'échantillon est placé juste après la première contrepartie (le nom sur la ruche).
    private static string WithSample(string benefits, string marker, string line)
    {
        if (benefits.Contains(marker, StringComparison.OrdinalIgnoreCase)) return benefits;
        var lines = benefits.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        lines.Insert(Math.Min(1, lines.Count), line);
        return string.Join('\n', lines);
    }

    private static async Task AddTeamBlockAsync(AppDbContext db)
    {
        if (await db.HomeSections.AnyAsync(s => s.Kind == "Equipe")) return;
        var order = (await db.HomeSections.MaxAsync(s => (int?)s.SortOrder) ?? 0) + 1;
        db.HomeSections.Add(new HomeSection
        {
            Kind = "Equipe", Title = "Les visages de la ruche", TitleEn = "The faces behind the hive",
            Subtitle = "Celles et ceux qui prennent soin des abeilles et de votre miel.",
            SubtitleEn = "The people who look after the bees and your honey.",
            SortOrder = order
        });
    }

    private static async Task AddPromotionsMenuAsync(AppDbContext db)
    {
        if (await db.MenuItems.AnyAsync(m => m.Url == "/Promotions")) return;
        var order = (await db.MenuItems.Where(m => !m.IsFooter && m.ParentId == null).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
        db.MenuItems.Add(new MenuItem { Label = "Promotions", LabelEn = "Offers", Url = "/Promotions", IsVisible = true, SortOrder = order });
    }

    private const string MenuHierarchyKey = "Menu.Hierarchy";

    private static async Task SeedWorkshopsAsync(AppDbContext db)
    {
        if (!await db.Workshops.AnyAsync())
        {
            var suitVisit = new Workshop { IsFamilyFriendly = true, Name = "Visite au rucher avec ouverture d’une ruche", Description = "Découvrez le travail des abeilles et approchez-vous d’une colonie avec l’accompagnement de l’apiculteur.", Conditions = "Combinaison intégrale et gants fournis. Activité dépendante de la météo et de l’état des colonies. À partir de 8 ans avec autorisation d’un responsable.", RequiresSuit = true, Price = 18m, IsVisible = true, SortOrder = 1 };
            var groupVisit = new Workshop { IsFamilyFriendly = true, Name = "Présentation de l’apiculture en groupe", Description = "Une rencontre autour de l’abeille, du rucher et du miel, sans combinaison nécessaire. Adaptée aux écoles, entreprises et groupes.", Conditions = "Observation de matériel, photos et démonstration extérieure selon la météo. Le nombre maximal de participants est défini pour chaque date.", RequiresSuit = false, Price = 9m, IsVisible = true, SortOrder = 2 };
            db.Workshops.AddRange(suitVisit, groupVisit);
            await db.SaveChangesAsync();

            var nextSaturday = NextWeekDay(DateTime.Today, DayOfWeek.Saturday);
            db.WorkshopSessions.AddRange(
                new WorkshopSession { WorkshopId = suitVisit.Id, StartsAt = nextSaturday.AddHours(14), DurationMinutes = 90, Capacity = 6, Location = "Rucher GUY's Bee", SpecificConditions = "Combinaison fournie", IsVisible = true },
                new WorkshopSession { WorkshopId = groupVisit.Id, StartsAt = nextSaturday.AddHours(10), DurationMinutes = 60, Capacity = 20, Location = "Rucher GUY's Bee", SpecificConditions = "Aucune combinaison nécessaire", IsVisible = true },
                new WorkshopSession { WorkshopId = groupVisit.Id, StartsAt = nextSaturday.AddDays(7).AddHours(10), DurationMinutes = 60, Capacity = 20, Location = "Rucher GUY's Bee", SpecificConditions = "Aucune combinaison nécessaire", IsVisible = true });
        }

        if (!await db.MenuItems.AnyAsync(m => m.Url == "/Animations"))
        {
            var order = (await db.MenuItems.Where(m => !m.IsFooter && m.ParentId == null).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
            db.MenuItems.Add(new MenuItem { Label = "Animations", LabelEn = "Activities", Url = "/Animations", IsVisible = true, SortOrder = order });
        }
        await db.SaveChangesAsync();
    }

    private static DateTime NextWeekDay(DateTime from, DayOfWeek day)
    {
        var delta = ((int)day - (int)from.DayOfWeek + 7) % 7;
        if (delta == 0) delta = 7;
        return from.AddDays(delta).Date;
    }

    private static async Task SeedSponsorshipAsync(AppDbContext db)
    {
        if (await db.SponsorshipPlans.AnyAsync()) return;

        db.SponsorshipPlans.AddRange(
            new SponsorshipPlan
            {
                Name = "La butineuse", Subtitle = "Un premier pas aux côtés de la colonie",
                Description = "Suivez simplement une ruche au fil de la saison.", MonthlyPrice = 12m, YearlyPrice = 140m,
                Benefits = "Votre nom inscrit sur la ruche\nUn petit échantillon de miel de la ruche\nDes nouvelles de la colonie par e-mail\nDes photos au fil de la saison",
                IsOnlineEnabled = true, IsVisible = true, SortOrder = 1
            },
            new SponsorshipPlan
            {
                Name = "La travailleuse", Subtitle = "Une découverte partagée du rucher",
                Description = "Entretenez un lien plus proche avec la ruche et son apiculteur.", MonthlyPrice = 22m, YearlyPrice = 250m,
                Benefits = "Votre nom inscrit sur la ruche\nUn petit échantillon de miel de la ruche\nDes nouvelles régulières avec photos\nUne visite guidée en petit groupe\n2 pots de miel de la ruche selon la récolte",
                IsFeatured = true, IsOnlineEnabled = true, IsVisible = true, SortOrder = 2
            },
            new SponsorshipPlan
            {
                Name = "La gardienne", Subtitle = "Une expérience privilégiée au cœur du rucher",
                Description = "Partagez une saison complète avec une contrepartie plus personnelle.", MonthlyPrice = 38m, YearlyPrice = 430m,
                Benefits = "Votre nom ou celui d'un proche sur la ruche\nUn petit échantillon de miel de la ruche\nDes nouvelles régulières avec photos\nUne visite privée avec combinaison fournie\n4 pots de miel de la ruche selon la récolte",
                IsOnlineEnabled = true, IsVisible = true, SortOrder = 3
            });

        if (!await db.MenuItems.AnyAsync(m => m.Url == "/Parrainage"))
        {
            var order = (await db.MenuItems.Where(m => !m.IsFooter && m.ParentId == null).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
            db.MenuItems.Add(new MenuItem { Label = "Parrainer une ruche", LabelEn = "Sponsor a hive", Url = "/Parrainage", IsVisible = true, SortOrder = order });
        }

        await db.SaveChangesAsync();
    }

    private static async Task MigratePublicNavigationAsync(AppDbContext db)
    {
        var menu = await db.MenuItems.ToListAsync();
        foreach (var home in menu.Where(Components.MenuViewComponent.IsHomeLink))
            home.IsVisible = false;

        var contact = menu.FirstOrDefault(Components.MenuViewComponent.HasContactLabel);
        if (contact is not null)
        {
            contact.ParentId = null;
            contact.IsFooter = true;
            contact.IsVisible = true;
            var lastFooterOrder = menu.Where(m => m.IsFooter && m.Id != contact.Id)
                .Select(m => (int?)m.SortOrder).Max() ?? 0;
            contact.SortOrder = lastFooterOrder + 1;
        }

        await db.SaveChangesAsync();
    }

    private static async Task MigrateFooterNavigationAsync(AppDbContext db)
    {
        var faqItems = await db.MenuItems
            .Where(m => m.Url != null && m.Url.ToLower() == "/faq")
            .OrderByDescending(m => m.IsFooter)
            .ThenByDescending(m => m.IsVisible)
            .ThenBy(m => m.Id)
            .ToListAsync();
        var faq = faqItems.FirstOrDefault();
        if (faq is null)
        {
            faq = new MenuItem { Label = "FAQ", LabelEn = "FAQ", Url = "/Faq", IsFooter = true, IsVisible = true };
            db.MenuItems.Add(faq);
        }

        faq.Label = "FAQ";
        faq.LabelEn = "FAQ";
        faq.ParentId = null;
        faq.IsFooter = true;
        faq.IsVisible = true;
        faq.SortOrder = (await db.MenuItems.Where(m => m.IsFooter && m.Id != faq.Id)
            .MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;

        foreach (var duplicate in faqItems.Where(item => item.Id != faq.Id))
            duplicate.IsVisible = false;

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Ancien menu : le groupe « Découvrir » était déduit automatiquement. On le transforme une fois
    /// en vrai titre principal avec ses sous-liens, et on fige l'ordre d'affichage historique.
    /// </summary>
    private static async Task MigrateMenuHierarchyAsync(AppDbContext db)
    {
        if (await db.SiteSettings.AnyAsync(s => s.Key == MenuHierarchyKey)) return;

        var all = await db.MenuItems.Where(m => !m.IsFooter).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        var visible = all.Where(m => m.IsVisible).ToList();
        var products = Components.MenuViewComponent.FindProductsRoot(visible.Where(m => m.ParentId is null));
        var pool = visible.Where(i => !Components.MenuViewComponent.IsRangeLink(i) || i.Id == products?.Id).ToList();

        MenuItem? Take(Func<MenuItem, bool> predicate)
        {
            var found = pool.FirstOrDefault(predicate);
            if (found is not null) pool.Remove(found);
            return found;
        }

        var ordered = new List<MenuItem>();
        void Add(MenuItem? m) { if (m is not null) ordered.Add(m); }
        Add(Take(Components.MenuViewComponent.IsHomeLink));
        if (products is not null) { pool.RemoveAll(x => x.Id == products.Id); ordered.Add(products); }
        Add(Take(Components.MenuViewComponent.HasExploitationLabel));
        Add(Take(Components.MenuViewComponent.HasPrestationsLabel));
        Add(Take(Components.MenuViewComponent.HasFindUsLabel));
        Add(Take(Components.MenuViewComponent.HasContactLabel));

        if (pool.Count > 0)
        {
            var label = await db.SiteSettings.Where(s => s.Key == "Menu.DiscoverLabel").Select(s => s.Value).FirstOrDefaultAsync();
            var group = new MenuItem
            {
                Label = string.IsNullOrWhiteSpace(label) ? "Découvrir" : label.Trim(),
                LabelEn = string.IsNullOrWhiteSpace(label) || label.Trim() == "Découvrir" ? "Discover" : null,
                Url = pool[0].Url,
                IsVisible = true
            };
            db.MenuItems.Add(group);
            await db.SaveChangesAsync();
            var order = 1;
            foreach (var child in pool) { child.ParentId = group.Id; child.SortOrder = order++; }
            ordered.Add(group);
        }

        var rank = 1;
        foreach (var m in ordered) m.SortOrder = rank++;
        foreach (var m in all.Where(m => !ordered.Contains(m) && m.ParentId is null && !pool.Contains(m))) m.SortOrder = rank++;

        db.SiteSettings.Add(new Data.Entities.SiteSetting { Key = MenuHierarchyKey, Value = "1" });
        await db.SaveChangesAsync();
    }

    /// <summary>Retourne vrai si la colonne vient d'être ajoutée.</summary>
    private static async Task<bool> AddColumnIfMissingAsync(AppDbContext db, string table, string column, string definition)
    {
        var exists = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info({table}) WHERE name = {column}")
            .SingleAsync() > 0;
        if (!exists)
        {
            // Des noms de table et de colonne ne peuvent pas être passés en paramètres ; ils viennent uniquement du code.
#pragma warning disable EF1002
            await db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
#pragma warning restore EF1002
        }
        return !exists;
    }

    private static async Task SeedAdminAsync(IServiceProvider services, ILogger logger)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        if (!await roles.RoleExistsAsync(AdminRole))
            await roles.CreateAsync(new IdentityRole(AdminRole));

        if ((await users.GetUsersInRoleAsync(AdminRole)).Count > 0) return;

        var email = config["Admin:Email"] ?? "admin@guysbee.local";
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Le premier compte administrateur ne peut pas être créé sans le secret Admin:Password.");

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Création de l'administrateur impossible : {Errors}",
                string.Join(" ; ", result.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(user, AdminRole);
        logger.LogInformation("Compte administrateur créé pour {Email}.", email);
    }
}
