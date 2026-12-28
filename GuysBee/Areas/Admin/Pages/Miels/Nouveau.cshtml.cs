using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Miels;

public class NouveauModel : PageModel
{
    private readonly AppDbContext _db;
    public NouveauModel(AppDbContext db) => _db = db;

    [BindProperty] public ProductInput Input { get; set; } = new();
    [BindProperty] public PotInput Pot { get; set; } = new();
    [BindProperty(SupportsGet = true)] public bool Coffret { get; set; }

    public List<Category> Categories { get; private set; } = new();
    public List<BundleComponentOption> BundleComponents { get; private set; } = new();

    public async Task OnGetAsync()
    {
        await LoadAsync();
        Input.IsBundle = Coffret;
        Input.CategoryId = Coffret
            ? Categories.FirstOrDefault(c => c.Slug == MarketingSeeder.BundleRangeSlug)?.Id
            : Categories.FirstOrDefault(c => c.Slug != MarketingSeeder.BundleRangeSlug)?.Id;
        Pot = new PotInput { Label = Coffret ? "Coffret" : null, BundleParts = BundlePartsFor(null) };
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        var name = Input.Name?.Trim() ?? "";
        if (name.Length == 0 || string.IsNullOrWhiteSpace(Input.ShortDescription))
            return Invalid("Indiquez le nom et la description courte.", "Enter a name and a short description.");
        if (Coffret)
        {
            Input.IsBundle = true;
            Input.CategoryId = Categories.FirstOrDefault(c => c.Slug == MarketingSeeder.BundleRangeSlug)?.Id;
            if (!HasValidBundleParts(Pot))
                return Invalid("Choisissez au moins un produit à mettre dans le coffret.", "Choose at least one product for the gift box.");
        }
        else
        {
            Input.IsBundle = false;
        }
        if (Input.CategoryId is null || Categories.All(c => c.Id != Input.CategoryId))
            return Invalid("Cette gamme n'existe plus.", "This range no longer exists.");
        var stock = 0;
        var weight = 0;
        if (!AdminInput.TryPrice(Pot.Price, out var price)
            || (!string.IsNullOrWhiteSpace(Pot.Stock) && !AdminInput.TryCount(Pot.Stock, out stock))
            || (!string.IsNullOrWhiteSpace(Pot.Weight) && !AdminInput.TryCount(Pot.Weight, out weight)))
            return Invalid("Vérifiez le prix, le stock et le poids.", "Check the price, stock and weight.");

        var baseSlug = TextTools.Slugify(name);
        if (baseSlug.Length == 0) baseSlug = "produit";
        var slug = baseSlug;
        for (var n = 2; await _db.Products.AnyAsync(x => x.Slug == slug); n++) slug = $"{baseSlug}-{n}";
        var max = await _db.Products.Select(x => (int?)x.SortOrder).MaxAsync() ?? 0;
        var product = new Product
        {
            Name = name,
            Slug = slug,
            ShortDescription = Input.ShortDescription.Trim(),
            CategoryId = Input.CategoryId,
            IsBundle = Input.IsBundle,
            IsActive = false,
            SortOrder = max + 1
        };
        var variant = new ProductVariant
        {
            Label = string.IsNullOrWhiteSpace(Pot.Label) ? (Input.IsBundle ? "Coffret" : "Unité") : Pot.Label.Trim(),
            Price = price,
            ShippingWeightGrams = weight,
            Stock = stock
        };
        if (Input.IsBundle)
        {
            var order = 0;
            foreach (var component in BundleComponents)
            {
                var part = Pot.BundleParts.FirstOrDefault(x => x.ComponentVariantId == component.Id);
                if (part is not { Quantity: > 0 }) continue;
                variant.BundleItems.Add(new ProductBundleItem
                {
                    ComponentVariantId = component.Id,
                    Quantity = part.Quantity,
                    SortOrder = order++
                });
            }
        }
        product.Variants.Add(variant);
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        HttpContext.Items[DraftRender.TargetKey] = $"/Produits/{product.Slug}?{DraftPreview.Query}=1";
        TempData["Message"] = Input.IsBundle
            ? SiteText.Pick($"Le coffret « {name} » est créé avec sa composition. Ajoutez sa photo, vérifiez son stock puis rendez-le visible.",
                $"The gift box ‘{name}’ has been created with its contents. Add a photo, check stock, then make it visible.")
            : SiteText.Pick($"« {name} » est créé, mais encore masqué. Ajoutez ses photos, activez « Visible sur le site » puis enregistrez.",
                $"‘{name}’ has been created but is still hidden. Add its photos, turn on ‘Visible on the website’, then save.");
        return RedirectToPage("Edit", new { id = product.Id });
    }

    private async Task LoadAsync()
    {
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        var components = await _db.ProductVariants.AsNoTracking().Include(v => v.Product)
            .Where(v => v.IsActive && v.Product!.IsActive && !v.Product.IsBundle)
            .OrderBy(v => v.Product!.SortOrder).ThenBy(v => v.Id)
            .ToListAsync();
        BundleComponents = components.Select(v => new BundleComponentOption(
            v.Id,
            $"{SiteText.Pick(v.Product!.Name, v.Product.NameEn)} — {SiteText.Pick(v.Label, v.LabelEn)}"))
            .ToList();
    }

    private List<BundlePartInput> BundlePartsFor(ProductVariant? variant)
    {
        var quantities = variant?.BundleItems.ToDictionary(item => item.ComponentVariantId, item => item.Quantity)
            ?? new Dictionary<int, int>();
        return BundleComponents.Select(component => new BundlePartInput
        {
            ComponentVariantId = component.Id,
            Quantity = quantities.GetValueOrDefault(component.Id)
        }).ToList();
    }

    private bool HasValidBundleParts(PotInput pot)
    {
        var allowedIds = BundleComponents.Select(component => component.Id).ToHashSet();
        return pot.BundleParts.All(part => allowedIds.Contains(part.ComponentVariantId)
                && part.Quantity is >= 0 and <= 99)
            && pot.BundleParts.Any(part => part.Quantity > 0);
    }

    private PageResult Invalid(string french, string english)
    {
        TempData["Error"] = SiteText.Pick(french, english);
        return Page();
    }
}
