using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class FideliteModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly LoyaltyService _loyalty;
    private readonly ShopSettings _shop;

    public FideliteModel(AppDbContext db, LoyaltyService loyalty, ShopSettings shop)
    {
        _db = db;
        _loyalty = loyalty;
        _shop = shop;
    }

    public ContentPage PageData { get; private set; } = null!;
    public IReadOnlyList<LoyaltyOffer> OrderGifts { get; private set; } = [];
    public IReadOnlyList<LoyaltyOffer> TotalGifts { get; private set; } = [];
    public LoyaltyResult? Journey { get; private set; }
    public LoyaltyPageSettings PageSettings { get; private set; } = new();
    public bool Enabled { get; private set; }
    public bool AccountsEnabled { get; private set; }
    public bool IsPreview { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        IsPreview = DraftPreview.Requested(HttpContext);
        var page = await _db.ContentPages.AsNoTracking()
            .Include(p => p.HeroMedia)
            .FirstOrDefaultAsync(p => p.Key == "fidelite");
        if (page is null || (!page.IsPublished && !IsPreview)) return NotFound();

        Enabled = await _loyalty.IsSwitchedOnAsync();
        AccountsEnabled = (await _shop.GetAsync()).AccountsEnabled;
        if ((!Enabled || !AccountsEnabled) && !IsPreview) return NotFound();

        PageData = page;
        PageSettings = await LoyaltyPageSettings.LoadAsync(_db);
        var offers = (await _loyalty.LoadGiftsAsync())
            .Where(g => g.IsActive)
            .Select(g => LoyaltyService.ToOffer(g))
            .OfType<LoyaltyOffer>()
            .ToList();
        OrderGifts = offers.Where(g => g.Scope == LoyaltyScope.SingleOrder).ToList();
        TotalGifts = offers.Where(g => g.Scope == LoyaltyScope.AllOrders).ToList();
        Journey = await _loyalty.JourneyAsync(User);
        return Page();
    }
}
