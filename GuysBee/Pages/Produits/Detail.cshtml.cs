using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Produits;

public class DetailModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly GalleryService _gallery;
    public DetailModel(AppDbContext db, GalleryService gallery) { _db = db; _gallery = gallery; }

    public Product Product { get; private set; } = null!;
    public List<PhotoItem> Photos { get; private set; } = new();
    public MarketingIdeaRow? Tasting { get; private set; }
    public List<MarketOccurrence> Markets { get; private set; } = new();
    public List<SalePoint> Shops { get; private set; } = new();
    public List<Product> Suggestions { get; private set; } = new();
    public List<Testimonial> Reviews { get; private set; } = new();

    public async Task<IActionResult> OnPostNotifyAsync(string slug, string email)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
        if (product is null) return NotFound();

        email = email?.Trim() ?? "";
        try
        {
            var validator = new System.ComponentModel.DataAnnotations.EmailAddressAttribute();
            if (!validator.IsValid(email))
            {
                TempData["Error"] = "Merci d’indiquer une adresse e-mail valide.";
                return RedirectToPage(new { slug });
            }

            _db.ContactMessages.Add(new ContactMessage
            {
                Name = "Demande de disponibilité",
                Email = email,
                Subject = $"Produit attendu : {product.Name}",
                Body = $"Le client souhaite être informé dès que « {product.Name} » est de nouveau disponible.",
                IsRead = false,
                CreatedUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            TempData["Message"] = "Votre demande est enregistrée. Vous serez informé dès la disponibilité du produit.";
            return RedirectToPage(new { slug });
        }
        catch
        {
            TempData["Error"] = "Impossible d’enregistrer votre demande pour le moment.";
            return RedirectToPage(new { slug });
        }
    }

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Variants).ThenInclude(v => v.BundleItems)
                .ThenInclude(item => item.ComponentVariant).ThenInclude(component => component!.Product)
            .Include(p => p.MainMedia).Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug);
        if (product is null || (!product.IsActive && !DraftPreview.Requested(HttpContext))) return NotFound();
        Product = product;
        Photos = GalleryService.Compose(product.MainMedia, await _gallery.LoadAsync(GalleryOwner.Product, product.Id));

        if (product.Category?.Slug == "miels")
        {
            var tasting = MarketingPreview.Read(HttpContext, MarketingIdea.Tasting)
                ?? await MarketingIdeas.LoadAsync(_db, MarketingIdea.Tasting, HttpContext.RequestAborted);
            if (tasting.Enabled)
                Tasting = tasting.Rows.Take(MarketingIdeas.RowCount(MarketingIdea.Tasting))
                    .FirstOrDefault(row => row.ProductId == product.Id && row.HasTastingDetails);
        }

        var markets = await _db.MarketEvents.AsNoTracking().Where(e => e.IsVisible).ToListAsync();
        Markets = MarketSchedule.Upcoming(markets, DateTime.Now).Take(3).ToList();
        Shops = await _db.SalePoints.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name).Take(3).ToListAsync();

        var others = await _db.Products.AsNoTracking().Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive && p.Id != product.Id).OrderBy(p => p.SortOrder).ToListAsync();
        // Les idées cadeaux passent d'abord, puis les autres miels.
        Suggestions = others.OrderBy(p => p.IsInRange(MarketingSeeder.GiftRangeSlug) ? 0 : 1).Take(3).ToList();

        var reviews = await _db.Testimonials.AsNoTracking().Include(t => t.Product)
            .Where(t => t.IsVisible && t.HasConsent && (t.ProductId == product.Id || t.ProductId == null))
            .OrderByDescending(t => t.ProductId == product.Id).ThenBy(t => t.SortOrder).Take(2).ToListAsync();
        Reviews = reviews;
        return Page();
    }
}
