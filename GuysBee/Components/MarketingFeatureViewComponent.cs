using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Components;

public sealed record MarketingFeature(
    MarketingIdea Idea, string Title, string Body, IReadOnlyList<MarketingIdeaRow> Rows,
    IReadOnlyDictionary<int, Product> Products, MediaAsset? Photo, string? HarvestMonth, MarketOccurrence? Market);

public class MarketingFeatureViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(MarketingIdea idea, IReadOnlyList<MarketEvent>? markets = null)
    {
        var ct = HttpContext.RequestAborted;
        var content = await MarketingIdeas.LoadAsync(db, idea, ct);
        if (!content.Enabled) return Content("");

        var definition = MarketingIdeas.All.Single(d => d.Idea == idea);
        var title = SiteText.Pick(content.Title, content.TitleEn);
        if (string.IsNullOrWhiteSpace(title)) title = definition.DisplayTitle;
        var body = SiteText.Pick(content.Body, content.BodyEn);
        var rows = content.Rows.Take(MarketingIdeas.RowCount(idea)).ToList();
        var products = new Dictionary<int, Product>();
        MediaAsset? photo = null;
        MarketOccurrence? market = null;
        string? harvestMonth = null;
        if (idea is MarketingIdea.Tasting or MarketingIdea.Gifts or MarketingIdea.Harvest)
        {
            var ids = idea == MarketingIdea.Harvest
                ? new[] { content.ProductId }
                : rows.Select(r => r.ProductId).Distinct().ToArray();
            var category = idea == MarketingIdea.Gifts ? MarketingSeeder.GiftRangeSlug : "miels";
            var query = db.Products.AsNoTracking().Where(p =>
                ids.Contains(p.Id) && p.IsActive && p.Category != null && p.Category.Slug == category);
            if (idea == MarketingIdea.Harvest) query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Stock > 0));
            products = await query.ToDictionaryAsync(p => p.Id, ct);
        }

        if (MarketingIdeas.HasPhoto(idea) && content.MediaId is int id)
            photo = await db.MediaAssets.AsNoTracking()
                .SingleOrDefaultAsync(p => p.Id == id && p.Status == MediaStatus.Published && p.Kind == MediaKind.Image, ct);

        switch (idea)
        {
            case MarketingIdea.Tasting:
                rows = rows.Where(r => r.HasTastingDetails && r.ProductId is int id && products.ContainsKey(id)).ToList();
                if (rows.Count < 2) return Content("");
                break;
            case MarketingIdea.Gifts:
                rows = rows.Where(r => !string.IsNullOrWhiteSpace(r.Label) &&
                    (r.ProductId is null || products.ContainsKey(r.ProductId.Value))).ToList();
                if (rows.Count == 0) return Content("");
                break;
            case MarketingIdea.Harvest:
                if (products.Count == 0 || photo is null) return Content("");
                if (DateOnly.TryParseExact(content.HarvestMonth + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
                    harvestMonth = month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
                break;
            case MarketingIdea.Event:
                if (photo is null) return Content("");
                break;
            case MarketingIdea.NextMarket:
                market = MarketSchedule.Upcoming(markets ?? [], DateTime.Now).FirstOrDefault();
                if (market is null) return Content("");
                break;
        }

        return View(new MarketingFeature(idea, title, body, rows, products, photo, harvestMonth, market));
    }
}
