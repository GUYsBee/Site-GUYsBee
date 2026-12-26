using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class PromotionsModel : PageModel
{
    private readonly AppDbContext _db;
    public PromotionsModel(AppDbContext db) => _db = db;

    public PromotionPageTexts Texts { get; private set; } = null!;
    public List<Product> Products { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Texts = await PromotionPageTexts.LoadAsync(_db);
        var candidates = await _db.Products.AsNoTracking()
            .Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive && p.Variants.Any(v => v.IsActive && v.PromoPrice != null))
            .OrderBy(p => p.SortOrder).ToListAsync();
        Products = candidates.Where(p => p.Variants.Any(v => v.IsActive && v.IsOnPromo(DateTime.Now))).ToList();
    }
}
