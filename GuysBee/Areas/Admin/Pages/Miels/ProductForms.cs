namespace GuysBee.Areas.Admin.Pages.Miels;

/// <summary>Un format de pot tel que saisi. Les valeurs « Original » évitent d'écraser un stock modifié par une commande.</summary>
public class PotInput
{
    public int Id { get; set; }
    public string? Label { get; set; }
    public string? LabelEn { get; set; }
    public string? Price { get; set; }
    public string? Stock { get; set; }
    public string? Weight { get; set; }
    public bool IsActive { get; set; }
    public string? OriginalPrice { get; set; }
    public string? OriginalStock { get; set; }
    public List<BundlePartInput> BundleParts { get; set; } = new();
}

public class ProductInput
{
    public string? Name { get; set; }
    public string? NameEn { get; set; }
    public string? ShortDescription { get; set; }
    public string? ShortDescriptionEn { get; set; }
    public string? LongDescription { get; set; }
    public string? LongDescriptionEn { get; set; }
    public string? Origin { get; set; }
    public string? OriginEn { get; set; }
    public string? UsageTips { get; set; }
    public string? UsageTipsEn { get; set; }
    public int? CategoryId { get; set; }
    public int? MainMediaId { get; set; }
    public bool IsActive { get; set; }
    public bool IsBundle { get; set; }
    public bool IsGiftIdea { get; set; }
    public GuysBee.Data.Entities.ProductBadge Badge { get; set; }
}

public class BundlePartInput
{
    public int ComponentVariantId { get; set; }
    public int Quantity { get; set; }
}

public record BundleComponentOption(int Id, string Label);

public class GiftInput
{
    public int ProductId { get; set; }
    public bool Selected { get; set; }
    public bool Original { get; set; }
}
