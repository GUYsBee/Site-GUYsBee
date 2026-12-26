using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Avis;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Testimonial> Reviews { get; private set; } = new();
    public List<Product> Products { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Reviews = await _db.Testimonials.AsNoTracking().OrderBy(t => t.SortOrder).ThenByDescending(t => t.CreatedUtc).ToListAsync();
        Products = await _db.Products.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? id, string? author, string? context, string? text, string? textEn,
        int? productId, bool hasConsent, bool isVisible)
    {
        if (string.IsNullOrWhiteSpace(author) || string.IsNullOrWhiteSpace(text))
        {
            TempData["Error"] = SiteText.Pick("Indiquez le prénom du client et ce qu'il a dit.", "Enter the customer's first name and what they said.");
            return RedirectToPage();
        }
        var review = id is null ? null : await _db.Testimonials.FindAsync(id);
        if (id is not null && review is null) return NotFound();
        if (review is null)
        {
            review = new Testimonial { SortOrder = 0, CreatedUtc = DateTime.UtcNow };
            _db.Testimonials.Add(review);
        }
        review.Author = author.Trim();
        review.Context = string.IsNullOrWhiteSpace(context) ? null : context.Trim();
        review.Text = text.Trim();
        review.TextEn = string.IsNullOrWhiteSpace(textEn) ? null : textEn.Trim();
        review.ProductId = productId is not null && await _db.Products.AnyAsync(p => p.Id == productId) ? productId : null;
        review.HasConsent = hasConsent;
        review.IsVisible = isVisible && hasConsent;
        await _db.SaveChangesAsync();

        if (isVisible && !hasConsent)
            TempData["Error"] = SiteText.Pick("Avis enregistré mais masqué : cochez l'accord du client pour le publier.", "Review saved but hidden: tick the customer's permission to publish it.");
        else
            TempData["Message"] = SiteText.Pick("Avis enregistré.", "Review saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var review = await _db.Testimonials.FindAsync(id);
        if (review is not null)
        {
            _db.Testimonials.Remove(review);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Avis supprimé.", "Review deleted.");
        }
        return RedirectToPage();
    }
}
