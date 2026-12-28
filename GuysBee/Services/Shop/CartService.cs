using System.Text.Json;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services.Shop;

public record CartItem(int VariantId, string Label, decimal UnitPrice, int Quantity, int WeightGrams,
    int? WorkshopSessionId = null, int? SponsorshipPlanId = null, MediaAsset? Media = null,
    string? ProductSlug = null, string? DisplayName = null, string? DisplayDetail = null, bool IsBundle = false)
{
    public string Key => WorkshopSessionId.HasValue
        ? $"w:{WorkshopSessionId.Value}"
        : SponsorshipPlanId.HasValue
            ? $"s:{SponsorshipPlanId.Value}"
            : VariantId.ToString();
    public bool IsWorkshop => WorkshopSessionId.HasValue;
    public bool IsSponsorship => SponsorshipPlanId.HasValue;
    public bool IsPhysical => !IsWorkshop && !IsSponsorship;
    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartService
{
    private const string Key = "cart-v2";
    private const string LegacyKey = "cart";
    private readonly IHttpContextAccessor _accessor;
    private readonly AppDbContext _db;

    public CartService(IHttpContextAccessor accessor, AppDbContext db)
    {
        _accessor = accessor;
        _db = db;
    }

    private ISession? Session => _accessor.HttpContext?.Session;

    private Dictionary<string, int> Read()
    {
        var json = Session?.GetString(Key);
        if (string.IsNullOrEmpty(json))
        {
            var legacy = Session?.GetString(LegacyKey);
            if (!string.IsNullOrEmpty(legacy))
            {
                try { return NormalizeSponsorshipKeys(JsonSerializer.Deserialize<Dictionary<string, int>>(legacy) ?? new()); }
                catch (JsonException) { return new(); }
            }
            return new();
        }
        try { return NormalizeSponsorshipKeys(JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? new()); }
        catch (JsonException) { return new(); }
    }

    private void Write(Dictionary<string, int> cart) => Session?.SetString(Key, JsonSerializer.Serialize(cart));

    public int Count => Read().Values.Sum();

    public void Add(int variantId, int quantity) => AddKey(variantId.ToString(), quantity);
    public void AddWorkshop(int sessionId, int quantity) => AddKey($"w:{sessionId}", quantity);
    public async Task<bool> AddSponsorshipAsync(int planId, int quantity)
    {
        var available = await _db.SponsorshipPlans.AsNoTracking()
            .AnyAsync(p => p.Id == planId && p.IsVisible && p.IsOnlineEnabled);
        if (!available) return false;

        AddKey($"s:{planId}", quantity);
        return true;
    }

    private void AddKey(string key, int quantity)
    {
        var cart = Read();
        cart[key] = Math.Clamp(cart.GetValueOrDefault(key) + quantity, 1, 99);
        Write(cart);
    }

    public void SetQuantity(string key, int quantity)
    {
        var cart = Read();
        if (quantity <= 0) cart.Remove(key);
        else cart[key] = Math.Min(quantity, 99);
        Write(cart);
    }

    public void SetQuantity(int variantId, int quantity) => SetQuantity(variantId.ToString(), quantity);

    public void Clear()
    {
        Session?.Remove(Key);
        Session?.Remove(LegacyKey);
    }

    public async Task<List<CartItem>> LoadAsync()
    {
        var cart = Read();
        if (cart.Count == 0) return new();
        var result = new List<CartItem>();

        var variantIds = cart.Keys.Where(k => int.TryParse(k, out _)).Select(int.Parse).ToList();
        var variants = await _db.ProductVariants.AsNoTracking()
            .Include(v => v.Product).ThenInclude(p => p!.MainMedia)
            .Include(v => v.BundleItems).ThenInclude(item => item.ComponentVariant).ThenInclude(component => component!.Product)
            .Where(v => variantIds.Contains(v.Id) && v.IsActive && v.Product!.IsActive && v.Stock > 0).ToListAsync();
        result.AddRange(variants.Select(v =>
        {
            var productName = SiteText.Pick(v.Product!.Name, v.Product.NameEn);
            var variantLabel = SiteText.Pick(v.Label, v.LabelEn);
            var contents = v.Product.IsBundle ? v.BundleItems
                .Where(item => item.ComponentVariant?.Product is not null)
                .OrderBy(item => item.SortOrder).ThenBy(item => item.Id)
                .Select(item =>
                {
                    var component = item.ComponentVariant!;
                    var componentName = SiteText.Pick(component.Product!.Name, component.Product.NameEn);
                    var componentLabel = SiteText.Pick(component.Label, component.LabelEn);
                    return $"{item.Quantity} × {componentName} ({componentLabel})";
                }).ToList() : [];
            var detail = contents.Count == 0 ? variantLabel : $"{variantLabel} · {string.Join(", ", contents)}";
            return new CartItem(v.Id, $"{productName} - {detail}", v.EffectivePrice(DateTime.Now),
                Math.Min(cart[v.Id.ToString()], v.Stock), v.ShippingWeightGrams,
                Media: v.Product.MainMedia, ProductSlug: v.Product.Slug,
                DisplayName: productName, DisplayDetail: detail, IsBundle: v.Product.IsBundle);
        }));

        var sessionIds = cart.Keys.Where(k => k.StartsWith("w:") && int.TryParse(k[2..], out _))
            .Select(k => int.Parse(k[2..])).ToList();
        var sessions = await _db.WorkshopSessions.AsNoTracking()
            .Include(s => s.Workshop).ThenInclude(w => w!.Media)
            .Include(s => s.Bookings)
            .Where(s => sessionIds.Contains(s.Id) && s.IsVisible && s.Workshop!.IsVisible && s.StartsAt > DateTime.Now).ToListAsync();
        foreach (var session in sessions)
        {
            var occupied = session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
            var remaining = Math.Max(0, session.Capacity - occupied);
            if (remaining <= 0) continue;
            var workshopName = SiteText.Pick(session.Workshop!.Name, session.Workshop.NameEn);
            var detail = session.StartsAt.ToString(SiteText.IsEnglish ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy 'à' HH:mm");
            if (!string.IsNullOrWhiteSpace(session.Location)) detail += $" · {session.Location}";
            result.Add(new CartItem(0, $"{workshopName} - {detail}",
                session.Workshop.Price, Math.Min(cart[$"w:{session.Id}"], remaining), 0,
                WorkshopSessionId: session.Id, Media: session.Workshop.Media,
                DisplayName: workshopName, DisplayDetail: detail));
        }

        var sponsorshipKeys = cart.Keys
            .Select(key => TryParseSponsorshipKey(key, out var planId) ? (Key: key, PlanId: planId) : (Key: "", PlanId: 0))
            .Where(item => item.Key.Length > 0)
            .ToList();
        var sponsorshipIds = sponsorshipKeys.Select(item => item.PlanId).Distinct().ToList();
        var sponsorshipPlans = await _db.SponsorshipPlans.AsNoTracking()
            .Include(p => p.Media)
            .Where(p => sponsorshipIds.Contains(p.Id) && p.IsVisible && p.IsOnlineEnabled)
            .ToDictionaryAsync(p => p.Id);
        foreach (var item in sponsorshipKeys)
        {
            if (!sponsorshipPlans.TryGetValue(item.PlanId, out var plan)) continue;
            var period = SiteText.Pick("Valable pendant 12 mois", "Valid for 12 months");
            var name = SiteText.Pick(plan.Name, plan.NameEn);
            result.Add(new CartItem(0, $"{name} - {period}", plan.TwelveMonthPrice, Math.Clamp(cart[item.Key], 1, 99),
                0, null, plan.Id, plan.Media, DisplayName: name, DisplayDetail: period));
        }

        return result.OrderBy(i => i.Label).ToList();
    }

    private static bool TryParseSponsorshipKey(string key, out int planId)
    {
        planId = 0;
        var parts = key.Split(':');
        if (parts[0] != "s" || (parts.Length != 2 && parts.Length != 3) || !int.TryParse(parts[1], out planId))
            return false;
        return parts.Length == 2 || parts[2] is "a" or "m";
    }

    private static Dictionary<string, int> NormalizeSponsorshipKeys(Dictionary<string, int> cart)
    {
        foreach (var key in cart.Keys.Where(key => key.Count(c => c == ':') > 1).ToList())
        {
            if (!TryParseSponsorshipKey(key, out var planId)) continue;
            var quantity = Math.Clamp(cart[key], 1, 99);
            cart.Remove(key);
            var normalizedKey = $"s:{planId}";
            cart[normalizedKey] = Math.Clamp(cart.GetValueOrDefault(normalizedKey) + quantity, 1, 99);
        }
        return cart;
    }
}
