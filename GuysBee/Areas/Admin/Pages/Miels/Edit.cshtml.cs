using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Miels;

[RequestSizeLimit(GalleryService.MaxRequestBytes)]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    private readonly GalleryService _gallery;
    public EditModel(AppDbContext db, IHtmlCleaner cleaner, GalleryService gallery) { _db = db; _cleaner = cleaner; _gallery = gallery; }

    [BindProperty] public ProductInput Input { get; set; } = new();
    [BindProperty] public List<PotInput> Pots { get; set; } = new();
    [BindProperty] public PotInput NewPot { get; set; } = new();
    [BindProperty] public GalleryInput Gallery { get; set; } = new();

    public Product Product { get; private set; } = null!;
    public List<Category> Categories { get; private set; } = new();
    public List<MediaAsset> Medias { get; private set; } = new();
    public List<MediaAsset> Extras { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        var p = Product;
        Input = new ProductInput
        {
            Name = p.Name, NameEn = p.NameEn,
            ShortDescription = p.ShortDescription, ShortDescriptionEn = p.ShortDescriptionEn,
            LongDescription = p.LongDescription, LongDescriptionEn = p.LongDescriptionEn,
            Origin = p.Origin, OriginEn = p.OriginEn,
            UsageTips = p.UsageTips, UsageTipsEn = p.UsageTipsEn,
            CategoryId = p.CategoryId, MainMediaId = p.MainMediaId, IsActive = p.IsActive, Badge = p.Badge,
            IsGiftIdea = p.IsGiftIdea
        };
        Pots = p.Variants.OrderBy(v => v.Id).Select(v => new PotInput
        {
            Id = v.Id, Label = v.Label, LabelEn = v.LabelEn,
            Price = v.Price.ToString("0.00"), OriginalPrice = v.Price.ToString("0.00"),
            Stock = v.Stock.ToString(), OriginalStock = v.Stock.ToString(),
            Weight = v.ShippingWeightGrams.ToString(), IsActive = v.IsActive
        }).ToList();
        NewPot = new PotInput();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();

        if (string.IsNullOrWhiteSpace(Input.Name) || string.IsNullOrWhiteSpace(Input.ShortDescription))
            return Invalid("Le nom et la description courte sont obligatoires.", "Enter a name and a short description.");
        if (Input.CategoryId is not null && Categories.All(c => c.Id != Input.CategoryId))
            return Invalid("Cette gamme n'existe plus.", "This range no longer exists.");
        if (Input.MainMediaId is not null && Medias.All(m => m.Id != Input.MainMediaId))
            return Invalid("La photo choisie n'existe plus.", "The selected photo no longer exists.");

        foreach (var pot in Pots)
        {
            var v = Product.Variants.FirstOrDefault(x => x.Id == pot.Id);
            if (v is null) continue;
            if (!TryRead(pot, out var price, out var stock, out var weight))
                return Invalid($"Vérifiez le nom, le prix, le stock et le poids du format « {v.Label} ».", $"Check the name, price, stock and weight of size ‘{v.LabelEn ?? v.Label}’.");
            v.Label = pot.Label!.Trim();
            v.LabelEn = pot.LabelEn?.Trim();
            v.ShippingWeightGrams = weight;
            v.IsActive = pot.IsActive;
            if (pot.Price != pot.OriginalPrice) v.Price = price;
            if (pot.Stock != pot.OriginalStock) v.Stock = stock;
        }

        if (!string.IsNullOrWhiteSpace(NewPot.Label) || !string.IsNullOrWhiteSpace(NewPot.Price))
        {
            NewPot.Stock ??= "0";
            NewPot.Weight ??= "0";
            if (!TryRead(NewPot, out var price, out var stock, out var weight))
                return Invalid("Pour le nouveau pot, indiquez au moins son nom et son prix.", "For the new size, enter at least its name and price.");
            Product.Variants.Add(new ProductVariant
            {
                Label = NewPot.Label!.Trim(),
                LabelEn = NewPot.LabelEn?.Trim(),
                Price = price,
                Stock = stock,
                ShippingWeightGrams = weight
            });
        }

        var p = Product;
        var previousMain = p.MainMediaId;
        p.Name = Input.Name.Trim();
        p.NameEn = Input.NameEn?.Trim();
        p.ShortDescription = Input.ShortDescription.Trim();
        p.ShortDescriptionEn = Input.ShortDescriptionEn?.Trim();
        p.LongDescription = Clean(Input.LongDescription);
        p.LongDescriptionEn = Clean(Input.LongDescriptionEn);
        p.Origin = Input.Origin?.Trim();
        p.OriginEn = Input.OriginEn?.Trim();
        p.UsageTips = Clean(Input.UsageTips);
        p.UsageTipsEn = Clean(Input.UsageTipsEn);
        p.CategoryId = Input.CategoryId;
        p.MainMediaId = Input.MainMediaId;
        p.IsActive = Input.IsActive;
        p.IsGiftIdea = Input.IsGiftIdea;
        p.Badge = Enum.IsDefined(Input.Badge) ? Input.Badge : ProductBadge.Auto;
        p.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        var photos = await _gallery.SaveAsync(GalleryOwner.Product, p.Id, Gallery, previousMain, p.MainMediaId);
        p.MainMediaId = photos.MainMediaId;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {p.Name} » enregistré.", $"‘{SiteText.Pick(p.Name, p.NameEn)}’ saved.");
        if (photos.Errors.Count > 0) TempData["Error"] = string.Join(" ", photos.Errors);
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id)
    {
        var product = await _db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return false;
        Product = product;
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        Medias = await _db.MediaAssets.AsNoTracking().Where(m => m.Kind == MediaKind.Image).OrderBy(m => m.SortOrder).ToListAsync();
        Extras = await _gallery.LoadAsync(GalleryOwner.Product, id);
        return true;
    }

    // La page est réaffichée avec la saisie : rien de ce qui a été écrit n'est perdu.
    private PageResult Invalid(string french, string english)
    {
        TempData["Error"] = SiteText.Pick(french + " Rien n'a été enregistré.", english + " Nothing was saved.");
        return Page();
    }

    private static bool TryRead(PotInput pot, out decimal price, out int stock, out int weight)
    {
        var priceOk = AdminInput.TryPrice(pot.Price, out price);
        var stockOk = AdminInput.TryCount(pot.Stock, out stock);
        var weightOk = AdminInput.TryCount(pot.Weight, out weight);
        return priceOk && stockOk && weightOk && !string.IsNullOrWhiteSpace(pot.Label);
    }

    private string? Clean(string? html) => string.IsNullOrWhiteSpace(html) ? null : _cleaner.Clean(html);
}
