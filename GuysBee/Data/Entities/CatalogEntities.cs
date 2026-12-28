namespace GuysBee.Data.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? NameEn { get; set; }
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
    public string? DescriptionEn { get; set; }
    public string? MenuLabel { get; set; }
    public string? MenuLabelEn { get; set; }
    public int SortOrder { get; set; }
    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? NameEn { get; set; }
    public string Slug { get; set; } = "";
    public string ShortDescription { get; set; } = "";
    public string? ShortDescriptionEn { get; set; }
    public string? LongDescription { get; set; }
    public string? LongDescriptionEn { get; set; }
    /// <summary>Origine florale ou récolte (ex. printemps, châtaignier).</summary>
    public string? Origin { get; set; }
    public string? OriginEn { get; set; }
    public string? Ingredients { get; set; }
    public string? IngredientsEn { get; set; }
    public string? LabelMentions { get; set; }
    public string? LabelMentionsEn { get; set; }
    public string? UsageTips { get; set; }
    public string? UsageTipsEn { get; set; }
    public bool IsSeasonal { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Produit composé de plusieurs formats d'autres produits.</summary>
    public bool IsBundle { get; set; }
    /// <summary>Proposé aussi dans « Idées cadeaux », en plus de sa gamme.</summary>
    public bool IsGiftIdea { get; set; }
    public ProductBadge Badge { get; set; }
    public int SortOrder { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public int? MainMediaId { get; set; }
    public MediaAsset? MainMedia { get; set; }
    public List<ProductVariant> Variants { get; set; } = new();
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    /// <summary>Ex. « Pot 250 g ».</summary>
    public string Label { get; set; } = "";
    public string? LabelEn { get; set; }
    public decimal Price { get; set; }
    /// <summary>Poids d'expédition en grammes, emballage compris.</summary>
    public int ShippingWeightGrams { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal? PromoPrice { get; set; }
    public DateTime? PromoStartsOn { get; set; }
    public DateTime? PromoEndsOn { get; set; }
    /// <summary>L'offre s'arrête quand il ne reste que ce nombre de pots.</summary>
    public int? PromoStopAtStock { get; set; }
    public string? PromoLabel { get; set; }
    public string? PromoLabelEn { get; set; }
    public List<ProductBundleItem> BundleItems { get; set; } = new();
    public List<ProductBundleItem> IncludedInBundles { get; set; } = new();

    public bool IsOnPromo(DateTime now) => PromoPrice is { } promo && promo > 0 && promo < Price
        && Stock > (PromoStopAtStock ?? 0)
        && (PromoStartsOn is null || now.Date >= PromoStartsOn.Value.Date)
        && (PromoEndsOn is null || now.Date <= PromoEndsOn.Value.Date);

    public decimal EffectivePrice(DateTime now) => IsOnPromo(now) ? PromoPrice!.Value : Price;
}

public class ProductBundleItem
{
    public int Id { get; set; }
    public int BundleVariantId { get; set; }
    public ProductVariant? BundleVariant { get; set; }
    public int ComponentVariantId { get; set; }
    public ProductVariant? ComponentVariant { get; set; }
    public int Quantity { get; set; } = 1;
    public int SortOrder { get; set; }
}

public enum MediaKind { Image = 0, Video = 1 }
public enum MediaStatus { Draft = 0, Published = 1, Hidden = 2 }

public class MediaAsset
{
    public int Id { get; set; }
    public string SourceFileName { get; set; } = "";
    public string BaseName { get; set; } = "";
    /// <summary>Empreinte SHA-256 du fichier source (détection des doublons).</summary>
    public string ContentHash { get; set; } = "";
    public string? CaptionEn { get; set; }
    public string? AltTextEn { get; set; }
    public MediaKind Kind { get; set; }
    public MediaStatus Status { get; set; } = MediaStatus.Draft;
    public int Width { get; set; }
    public int Height { get; set; }
    public string? Caption { get; set; }
    public string? AltText { get; set; }
    /// <summary>Thème : ruche, récolte, produit, paysage, etc.</summary>
    public string? Theme { get; set; }
    public string? Season { get; set; }
    public DateTime? TakenOn { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Afficher cette photo dans le bandeau d'accueil (gb-hero).</summary>
    public bool ShowInHero { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public enum GalleryOwner { Product = 1, Prestation = 2, Workshop = 3, SponsorshipPlan = 4, Post = 5, SalePoint = 6, MarketEvent = 7, ContentPage = 8 }

/// <summary>Photo supplémentaire d'un produit, d'une prestation, etc. La photo principale reste sur la fiche elle-même.</summary>
public class GalleryPhoto
{
    public int Id { get; set; }
    public GalleryOwner Owner { get; set; }
    public int OwnerId { get; set; }
    public int MediaId { get; set; }
    public MediaAsset? Media { get; set; }
    public int SortOrder { get; set; }
}

public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? TitleEn { get; set; }
    public string Slug { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? SummaryEn { get; set; }
    public string Body { get; set; } = "";
    public string? BodyEn { get; set; }
    public int? CoverMediaId { get; set; }
    public MediaAsset? CoverMedia { get; set; }
    public bool IsPublished { get; set; }
    public DateTime PublishedUtc { get; set; } = DateTime.UtcNow;
}

public class SalePoint
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string City { get; set; } = "";
    public string? Schedule { get; set; }
    public string? ScheduleEn { get; set; }
    public string? Phone { get; set; }
    public string? Details { get; set; }
    public string? DetailsEn { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? MapUrl { get; set; }
    public string? PhotoBaseName { get; set; }
    public bool IsActive { get; set; } = true;}

public class MarketEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime EventDate { get; set; } = DateTime.Today;
    public DayOfWeek WeekDay { get; set; } = DayOfWeek.Saturday;
    public int DaysMask { get; set; } = 1 << 5;
    public string? Hours { get; set; }
    public string? Place { get; set; }
    public string? MapUrl { get; set; }
    public string? PhotoBaseName { get; set; }
    public string? Details { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsVisible { get; set; } = true;}

public class SiteSetting
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
