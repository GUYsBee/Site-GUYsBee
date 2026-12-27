using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class ParrainageModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ShopSettings _shop;
    private readonly IntegrationSettings _integrations;
    private readonly GalleryService _gallery;

    public ParrainageModel(AppDbContext db, ShopSettings shop, IntegrationSettings integrations, GalleryService gallery)
    {
        _db = db;
        _shop = shop;
        _integrations = integrations;
        _gallery = gallery;
    }

    public List<SponsorshipPlan> Plans { get; private set; } = new();
    public Dictionary<int, List<PhotoItem>> Photos { get; private set; } = new();
    public bool OrderingEnabled { get; private set; }
    public bool OnlinePaymentReady { get; private set; }
    public ExperienceBanner Banner { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Banner = await ExperienceBanners.LoadAsync(_db, ExperienceBanners.Parrainage);
        Plans = await _db.SponsorshipPlans.AsNoTracking().Include(p => p.Media)
            .Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        var extras = await _gallery.LoadAsync(GalleryOwner.SponsorshipPlan);
        Photos = Plans.ToDictionary(p => p.Id, p => GalleryService.Compose(p.Media, extras.GetValueOrDefault(p.Id)));
        var shop = await _shop.GetAsync();
        var paypal = await _integrations.GetPayPalAsync();
        OrderingEnabled = shop.Enabled;
        OnlinePaymentReady = paypal.Enabled && paypal.IsConfigured;
    }
}
