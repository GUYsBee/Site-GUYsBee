using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Miels;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Product> Products { get; private set; } = new();
    public List<Category> Categories { get; private set; } = new();
    public Dictionary<int, MediaAsset> Photos { get; private set; } = new();
    [BindProperty(SupportsGet = true)] public bool Coffrets { get; set; }

    public async Task OnGetAsync()
    {
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        Products = await _db.Products.AsNoTracking().Include(p => p.Variants)
            .Where(p => p.IsBundle == Coffrets)
            .OrderBy(p => p.SortOrder).ToListAsync();
        var ids = Products.Where(p => p.MainMediaId != null).Select(p => p.MainMediaId!.Value).ToList();
        Photos = await _db.MediaAssets.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id);
    }

    public async Task<IActionResult> OnPostSaveStockAsync(List<PotInput> pots, List<GiftInput> gifts)
    {
        var ids = pots.Select(p => p.Id).ToList();
        var variants = await _db.ProductVariants.Include(v => v.Product)
            .Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id);
        foreach (var input in pots)
        {
            if (!variants.TryGetValue(input.Id, out var v)) continue;
            if (!AdminInput.TryPrice(input.Price, out var price) || !AdminInput.TryCount(input.Stock, out var stock))
            {
                TempData["Error"] = SiteText.Pick($"Vérifiez le prix et le stock de « {v.Product!.Name}, {v.Label} ». Rien n'a été enregistré.",
                    $"Check the price and stock of ‘{v.Product.NameEn ?? v.Product.Name}, {v.LabelEn ?? v.Label}’. Nothing was saved.");
                return RedirectToPage(new { coffrets = Coffrets });
            }
            // Une valeur non retouchée ne doit pas écraser un stock diminué entre-temps par une commande.
            if (input.Price != input.OriginalPrice) v.Price = price;
            if (input.Stock != input.OriginalStock) v.Stock = stock;
        }
        var toggled = gifts.Where(g => g.Selected != g.Original).ToDictionary(g => g.ProductId, g => g.Selected);
        var toggledIds = toggled.Keys.ToList();
        foreach (var product in await _db.Products.Where(p => toggledIds.Contains(p.Id)).ToListAsync())
        {
            product.IsGiftIdea = toggled[product.Id];
            product.UpdatedUtc = DateTime.UtcNow;
        }
        var changed = await _db.SaveChangesAsync();
        TempData["Message"] = changed == 0
            ? SiteText.Pick("Aucun changement à enregistrer.", "Nothing to save.")
            : SiteText.Pick("Changements enregistrés.", "Changes saved.");
        return RedirectToPage(new { coffrets = Coffrets });
    }
}
