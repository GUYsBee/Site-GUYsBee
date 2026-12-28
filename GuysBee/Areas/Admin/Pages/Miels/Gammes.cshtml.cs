using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Miels;

public class GammesModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public GammesModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public List<Category> Categories { get; private set; } = new();
    public Category? GiftCategory { get; private set; }
    public List<Product> GiftProducts { get; private set; } = new();
    public Dictionary<int, int> ProductCounts { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        GiftCategory = Categories.FirstOrDefault(c => c.Slug == MarketingSeeder.GiftRangeSlug);
        GiftProducts = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.Category!.SortOrder).ThenBy(p => p.SortOrder).ThenBy(p => p.Name)
            .ToListAsync();
        ProductCounts = await _db.Products.Where(p => p.CategoryId != null)
            .GroupBy(p => p.CategoryId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count);
        if (GiftCategory is not null)
            ProductCounts[GiftCategory.Id] = GiftProducts.Count(p => p.IsInRange(MarketingSeeder.GiftRangeSlug));
    }

    public async Task<IActionResult> OnPostSaveCategoryAsync(int id, string name, string? description, string? menuLabel,
        string? nameEn, string? descriptionEn, string? menuLabelEn)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        TempData["EditedCategoryId"] = id;
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = SiteText.Pick("Le libellé de la gamme est obligatoire.", "Enter a name for the range.");
            return RedirectToPage();
        }
        c.Name = name.Trim();
        c.Description = string.IsNullOrWhiteSpace(description) ? null : _cleaner.Clean(description);
        c.NameEn = nameEn?.Trim();
        c.DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : _cleaner.Clean(descriptionEn);
        c.MenuLabel = string.IsNullOrWhiteSpace(menuLabel) ? null : menuLabel.Trim();
        c.MenuLabelEn = string.IsNullOrWhiteSpace(menuLabelEn) ? null : menuLabelEn.Trim();
        await _db.SaveChangesAsync();
        await SyncMenuAsync(c);
        TempData["Message"] = SiteText.Pick($"Gamme « {c.Name} » enregistrée.", $"Range ‘{SiteText.Pick(c.Name, c.NameEn)}’ saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveGiftPageAsync(string name, string? description, string? menuLabel,
        string? nameEn, string? descriptionEn, string? menuLabelEn)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Slug == MarketingSeeder.GiftRangeSlug);
        if (category is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = SiteText.Pick("Indiquez le nom de la page Idées cadeaux.", "Enter a name for the Gift ideas page.");
            return RedirectToPage(null, null, "idees-cadeaux");
        }
        category.Name = name.Trim();
        category.NameEn = string.IsNullOrWhiteSpace(nameEn) ? null : nameEn.Trim();
        category.Description = string.IsNullOrWhiteSpace(description) ? null : _cleaner.Clean(description);
        category.DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : _cleaner.Clean(descriptionEn);
        category.MenuLabel = string.IsNullOrWhiteSpace(menuLabel) ? category.Name : menuLabel.Trim();
        category.MenuLabelEn = string.IsNullOrWhiteSpace(menuLabelEn) ? category.NameEn : menuLabelEn.Trim();
        await _db.SaveChangesAsync();
        await SyncMenuAsync(category);
        TempData["Message"] = SiteText.Pick("Page Idées cadeaux enregistrée.", "Gift ideas page saved.");
        return RedirectToPage(null, null, "idees-cadeaux");
    }

    public async Task<IActionResult> OnPostSaveGiftProductsAsync(List<int>? productIds)
    {
        var selected = (productIds ?? []).ToHashSet();
        var products = await _db.Products.ToListAsync();
        foreach (var product in products.Where(p => !p.IsBundle))
            product.IsGiftIdea = selected.Contains(product.Id);
        var changed = await _db.SaveChangesAsync();
        TempData["Message"] = changed == 0
            ? SiteText.Pick("La sélection est déjà à jour.", "The selection is already up to date.")
            : SiteText.Pick("Produits affichés dans Idées cadeaux enregistrés.", "Gift ideas products saved.");
        return RedirectToPage(null, null, "idees-cadeaux");
    }

    public async Task<IActionResult> OnPostMoveCategoryAsync(int id, int direction)
    {
        var list = await _db.Categories.OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        var i = list.FindIndex(c => c.Id == id);
        var j = i + direction;
        if (i >= 0 && j >= 0 && j < list.Count) (list[i], list[j]) = (list[j], list[i]);
        for (var k = 0; k < list.Count; k++) list[k].SortOrder = k + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategoryAsync(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return RedirectToPage();
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme contient encore des produits : changez leur gamme avant de la supprimer.", "This range still contains products. Move them to another range before deleting it.");
            return RedirectToPage();
        }
        if (c.Slug == MarketingSeeder.GiftRangeSlug
            && await _db.Products.AnyAsync(p => p.IsGiftIdea || p.IsBundle))
        {
            TempData["Error"] = SiteText.Pick("Des produits sont proposés dans cette gamme : décochez-les dans « Mes produits » avant de la supprimer.", "Some products are shown in this range. Untick them under ‘My products’ before deleting it.");
            return RedirectToPage();
        }
        _db.Categories.Remove(c);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Gamme supprimée.", "Range deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCategoryMenuAsync(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        var url = "/Produits?gamme=" + c.Slug;
        if (await _db.MenuItems.AnyAsync(m => m.Url == url && !m.IsFooter))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme est déjà dans le menu.", "This range is already in the menu.");
            return RedirectToPage();
        }
        var max = await _db.MenuItems.Where(m => !m.IsFooter).Select(m => (int?)m.SortOrder).MaxAsync() ?? 0;
        _db.MenuItems.Add(new MenuItem { Label = c.Name, Url = url, SortOrder = max + 1 });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {c.Name} » ajouté au menu. Vous pouvez le déplacer dans Menu du site.",
            $"‘{SiteText.Pick(c.Name, c.NameEn)}’ added to the menu. You can move it in the site menu settings.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCategoryAsync(string name, string? menuLabel, string? description,
        string? nameEn, string? descriptionEn, string? menuLabelEn)
    {
        TempData["EditedCategoryId"] = 0;
        name = name?.Trim() ?? "";
        if (name.Length == 0)
        {
            TempData["Error"] = SiteText.Pick("Indiquez le nom de la gamme.", "Enter a name for the range.");
            return RedirectToPage();
        }
        var slug = TextTools.Slugify(name);
        if (slug.Length == 0 || await _db.Categories.AnyAsync(c => c.Slug == slug))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme existe déjà.", "This range already exists.");
            return RedirectToPage();
        }
        var max = await _db.Categories.Select(c => (int?)c.SortOrder).MaxAsync() ?? 0;
        var cat = new Category
        {
            Name = name,
            NameEn = nameEn?.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : _cleaner.Clean(description),
            DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : _cleaner.Clean(descriptionEn),
            Slug = slug,
            SortOrder = max + 1,
            MenuLabel = string.IsNullOrWhiteSpace(menuLabel) ? null : menuLabel.Trim(),
            MenuLabelEn = string.IsNullOrWhiteSpace(menuLabelEn) ? null : menuLabelEn.Trim()
        };
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        await SyncMenuAsync(cat);
        TempData["Message"] = SiteText.Pick($"Gamme « {name} » ajoutée.", $"Range ‘{SiteText.Pick(cat.Name, cat.NameEn)}’ added.");
        return RedirectToPage();
    }

    private async Task SyncMenuAsync(Category c)
    {
        var url = "/Produits?gamme=" + c.Slug;
        var item = await _db.MenuItems.FirstOrDefaultAsync(m => m.Url == url && !m.IsFooter);
        var label = c.MenuLabel?.Trim();
        if (string.IsNullOrEmpty(label))
        {
            if (item is not null) _db.MenuItems.Remove(item);
        }
        else if (item is null)
        {
            var max = await _db.MenuItems.Where(m => !m.IsFooter).Select(m => (int?)m.SortOrder).MaxAsync() ?? 0;
            _db.MenuItems.Add(new MenuItem
            {
                Label = label,
                LabelEn = string.IsNullOrWhiteSpace(c.MenuLabelEn) ? c.NameEn?.Trim() : c.MenuLabelEn.Trim(),
                Url = url,
                SortOrder = max + 1
            });
        }
        else
        {
            item.Label = label;
            item.LabelEn = string.IsNullOrWhiteSpace(c.MenuLabelEn) ? c.NameEn?.Trim() : c.MenuLabelEn.Trim();
        }
        await _db.SaveChangesAsync();
    }
}
