using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductBundleItem> ProductBundleItems => Set<ProductBundleItem>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<SalePoint> SalePoints => Set<SalePoint>();
    public DbSet<MarketEvent> MarketEvents => Set<MarketEvent>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<ShippingMethod> ShippingMethods => Set<ShippingMethod>();
    public DbSet<ShippingZone> ShippingZones => Set<ShippingZone>();
    public DbSet<ShippingRate> ShippingRates => Set<ShippingRate>();
    public DbSet<ContentPage> ContentPages => Set<ContentPage>();
    public DbSet<HomeSection> HomeSections => Set<HomeSection>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Prestation> Prestations => Set<Prestation>();
    public DbSet<SponsorshipPlan> SponsorshipPlans => Set<SponsorshipPlan>();
    public DbSet<Workshop> Workshops => Set<Workshop>();
    public DbSet<WorkshopSession> WorkshopSessions => Set<WorkshopSession>();
    public DbSet<WorkshopBooking> WorkshopBookings => Set<WorkshopBooking>();
    public DbSet<HiveCalendarEntry> HiveCalendarEntries => Set<HiveCalendarEntry>();
    public DbSet<GlossaryTerm> GlossaryTerms => Set<GlossaryTerm>();
    public DbSet<FaqItem> FaqItems => Set<FaqItem>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<LoyaltyGift> LoyaltyGifts => Set<LoyaltyGift>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<FarmValue> FarmValues => Set<FarmValue>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<HomeHighlight> HomeHighlights => Set<HomeHighlight>();
    public DbSet<Testimonial> Testimonials => Set<Testimonial>();
    public DbSet<SeasonalMessage> SeasonalMessages => Set<SeasonalMessage>();
    public DbSet<AccountingEntry> AccountingEntries => Set<AccountingEntry>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Category>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<Product>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<Post>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<MediaAsset>().HasIndex(x => x.SourceFileName).IsUnique();
        b.Entity<SiteSetting>().HasIndex(x => x.Key).IsUnique();
        b.Entity<Order>().HasIndex(x => x.Number).IsUnique();
        b.Entity<CustomerProfile>().HasIndex(x => x.UserId).IsUnique();
        b.Entity<ContentPage>().HasIndex(x => x.Key).IsUnique();
        b.Entity<ContentPage>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<EmailTemplate>().HasIndex(x => x.Key).IsUnique();
        b.Entity<GlossaryTerm>().HasIndex(x => x.Term).IsUnique();
        b.Entity<ContentPage>().HasOne(x => x.HeroMedia).WithMany().HasForeignKey(x => x.HeroMediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<HomeSection>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<HiveCalendarEntry>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Prestation>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<SponsorshipPlan>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<SponsorshipPlan>().Property(x => x.MonthlyPrice).HasPrecision(18, 2);
        b.Entity<SponsorshipPlan>().Property(x => x.YearlyPrice).HasPrecision(18, 2);
        b.Entity<Workshop>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<Workshop>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<WorkshopSession>().HasOne(x => x.Workshop).WithMany(x => x.Sessions).HasForeignKey(x => x.WorkshopId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<WorkshopSession>().HasIndex(x => x.StartsAt);
        b.Entity<WorkshopSession>().HasIndex(x => new { x.WorkshopId, x.StartsAt });
        b.Entity<WorkshopBooking>().HasIndex(x => new { x.WorkshopSessionId, x.Status });
        b.Entity<WorkshopBooking>().HasIndex(x => x.OrderId);
        b.Entity<WorkshopBooking>().HasOne(x => x.WorkshopSession).WithMany(x => x.Bookings).HasForeignKey(x => x.WorkshopSessionId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<WorkshopBooking>().HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<WorkshopBooking>().HasOne(x => x.OrderLine).WithMany().HasForeignKey(x => x.OrderLineId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ProductVariant>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<ProductVariant>().Property(x => x.PromoPrice).HasPrecision(18, 2);
        b.Entity<TeamMember>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<NewsletterSubscriber>().HasIndex(x => x.Email).IsUnique();
        b.Entity<HomeHighlight>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Testimonial>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<LoyaltyGift>().Property(x => x.MinAmount).HasPrecision(18, 2);
        b.Entity<LoyaltyGift>().HasOne(x => x.ProductVariant).WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<LoyaltyGift>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<OrderLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Entity<Order>().Property(x => x.ItemsTotal).HasPrecision(18, 2);
        b.Entity<Order>().Property(x => x.ShippingCost).HasPrecision(18, 2);
        b.Entity<Order>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<ShippingMethod>().Property(x => x.FreeAboveAmount).HasPrecision(18, 2);
        b.Entity<ShippingZone>().Property(x => x.FlatPrice).HasPrecision(18, 2);
        b.Entity<ShippingRate>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<AccountingEntry>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Invoice>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<Invoice>().Property(x => x.VatRate).HasPrecision(5, 2);
        b.Entity<Invoice>().HasIndex(x => new { x.Year, x.Sequence }).IsUnique();
        b.Entity<InvoiceLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);

        b.Entity<GalleryPhoto>().HasOne(x => x.Media).WithMany().HasForeignKey(x => x.MediaId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<GalleryPhoto>().HasIndex(x => new { x.Owner, x.OwnerId, x.MediaId }).IsUnique();
        b.Entity<Product>().HasOne(x => x.MainMedia).WithMany().HasForeignKey(x => x.MainMediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Product>().HasOne(x => x.Category).WithMany(c => c.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ProductBundleItem>().HasOne(x => x.BundleVariant).WithMany(v => v.BundleItems)
            .HasForeignKey(x => x.BundleVariantId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ProductBundleItem>().HasOne(x => x.ComponentVariant).WithMany(v => v.IncludedInBundles)
            .HasForeignKey(x => x.ComponentVariantId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ProductBundleItem>().HasIndex(x => new { x.BundleVariantId, x.ComponentVariantId }).IsUnique();
        b.Entity<Post>().HasOne(x => x.CoverMedia).WithMany().HasForeignKey(x => x.CoverMediaId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Order>().HasOne(x => x.ShippingMethod).WithMany().HasForeignKey(x => x.ShippingMethodId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<OrderLine>().HasOne(x => x.WorkshopSession).WithMany().HasForeignKey(x => x.WorkshopSessionId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<OrderLine>().HasOne(x => x.SponsorshipPlan).WithMany().HasForeignKey(x => x.SponsorshipPlanId).OnDelete(DeleteBehavior.SetNull);
    }
}
