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

    public List<Category> Categories { get; private set; } = new();

    public async Task OnGetAsync()
    {
        await LoadAsync();
        Input.CategoryId = Categories.FirstOrDefault()?.Id;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        var name = Input.Name?.Trim() ?? "";
        if (name.Length == 0 || string.IsNullOrWhiteSpace(Input.ShortDescription))
            return Invalid("Indiquez le nom et la description courte.", "Enter a name and a short description.");
        if (Input.CategoryId is not null && Categories.All(c => c.Id != Input.CategoryId))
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
            IsActive = false,
            SortOrder = max + 1
        };
        product.Variants.Add(new ProductVariant
        {
            Label = string.IsNullOrWhiteSpace(Pot.Label) ? "Unité" : Pot.Label.Trim(),
            Price = price,
            ShippingWeightGrams = weight,
            Stock = stock
        });
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        HttpContext.Items[DraftRender.TargetKey] = $"/Produits/{product.Slug}?{DraftPreview.Query}=1";
        TempData["Message"] = SiteText.Pick($"« {name} » est créé, mais encore masqué. Ajoutez ses photos, activez « Visible sur le site » puis enregistrez.",
            $"‘{name}’ has been created but is still hidden. Add its photos, turn on ‘Visible on the website’, then save.");
        return RedirectToPage("Edit", new { id = product.Id });
    }

    private async Task LoadAsync() =>
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();

    private PageResult Invalid(string french, string english)
    {
        TempData["Error"] = SiteText.Pick(french, english);
        return Page();
    }
}
