using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.EntityFrameworkCore;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages;

/// <summary>Une retouche faite en direct, à reporter sur le site. Original : la valeur affichée avant la retouche.</summary>
public record LiveEdit(string Kind, int Id, string? Value, string? Original);

public record LiveResult(bool Ok, string Message);

/// <summary>Enregistre les retouches faites en direct (carte à partager et page d'accueil). Tout est enregistré, ou rien.</summary>
public static class LiveEdits
{
    private sealed record Target(string? Current, Action<string> Apply, bool Required = true, int Max = 150);

    public static async Task<LiveResult> SaveAsync(AppDbContext db, List<LiveEdit>? edits)
    {
        if (edits is null || edits.Count == 0) return Refuse(Pick("Aucun changement à enregistrer.", "Nothing to save."));
        var now = DateTime.Now;
        var variants = new List<ProductVariant>();
        var promoted = new HashSet<int>();

        foreach (var edit in edits)
        {
            var value = (edit.Value ?? "").Replace("\r", "").Trim();
            if (edit.Kind is "price" or "promo" or "workshopPrice")
            {
                if (!AdminInput.TryPrice(value, out var price) || price <= 0)
                    return Refuse(Pick($"« {value} » n’est pas un prix. Exemple : 9,50.", $"‘{value}’ is not a price. Example: 9.50."));
                if (!AdminInput.TryPrice(edit.Original, out var original)) return Stale();
                if (edit.Kind == "workshopPrice")
                {
                    if (await db.Workshops.FindAsync(edit.Id) is not { } workshop || workshop.Price != original) return Stale();
                    workshop.Price = price;
                    continue;
                }
                if (await db.ProductVariants.FindAsync(edit.Id) is not { } variant) return Stale();
                if (original != (edit.Kind == "promo" ? variant.PromoPrice ?? 0 : variant.Price)) return Stale();
                // La promotion en cours est repérée avant de toucher au prix habituel.
                if (variant.IsOnPromo(now)) promoted.Add(variant.Id);
                if (edit.Kind == "promo") variant.PromoPrice = price; else variant.Price = price;
                variants.Add(variant);
                continue;
            }

            if (await FindAsync(db, edit.Kind, edit.Id) is not { } target) return Stale();
            if ((target.Current ?? "").Replace("\r", "").Trim() != (edit.Original ?? "").Replace("\r", "").Trim()) return Stale();
            if (target.Required && value.Length == 0) return Refuse(Pick("Ce champ ne peut pas être vide.", "This field cannot be empty."));
            if (value.Length > target.Max) return Refuse(Pick("Ce texte est trop long.", "This text is too long."));
            target.Apply(value);
        }

        if (variants.Any(v => promoted.Contains(v.Id) && v.PromoPrice >= v.Price))
            return Refuse(Pick("Le prix en promotion doit rester inférieur au prix habituel.", "The offer price must stay below the usual price."));

        await db.SaveChangesAsync();
        return new LiveResult(true, Pick("Changements enregistrés sur le site.", "Changes saved to the site."));
    }

    // La langue affichée décide du champ modifié.
    private static Target Text(string? french, string? english, Action<string> setFrench, Action<string> setEnglish,
        bool required = true, int max = 150) =>
        new(Pick(french, english), IsEnglish ? setEnglish : setFrench, required, max);

    private static async Task<Target?> FindAsync(AppDbContext db, string kind, int id)
    {
        switch (kind.Split('.')[0])
        {
            case "range" when await db.Categories.FindAsync(id) is { } c:
                return Text(c.Name, c.NameEn, v => c.Name = v, v => c.NameEn = v);
            case "product" when await db.Products.FindAsync(id) is { } p:
                return kind == "product.description"
                    ? Text(p.ShortDescription, p.ShortDescriptionEn, v => { p.ShortDescription = v; p.UpdatedUtc = DateTime.UtcNow; },
                        v => { p.ShortDescriptionEn = v; p.UpdatedUtc = DateTime.UtcNow; }, max: 600)
                    : Text(p.Name, p.NameEn, v => { p.Name = v; p.UpdatedUtc = DateTime.UtcNow; },
                        v => { p.NameEn = v; p.UpdatedUtc = DateTime.UtcNow; });
            case "format" when await db.ProductVariants.FindAsync(id) is { } f:
                return Text(f.Label, f.LabelEn, v => f.Label = v, v => f.LabelEn = v, max: 60);
            case "workshop" when await db.Workshops.FindAsync(id) is { } w:
                return Text(w.Name, w.NameEn, v => w.Name = v, v => w.NameEn = v);
            case "service" when await db.Prestations.FindAsync(id) is { } s:
                return Text(s.Title, s.TitleEn, v => s.Title = v, v => s.TitleEn = v);
            case "servicePrice" when await db.Prestations.FindAsync(id) is { } s:
                return Text(s.PriceInfo, s.PriceInfoEn, v => s.PriceInfo = v, v => s.PriceInfoEn = v, required: false, max: 60);
            case "plan" when await db.SponsorshipPlans.FindAsync(id) is { } plan:
                return Text(plan.Name, plan.NameEn, v => plan.Name = v, v => plan.NameEn = v);
            case "section" when await db.HomeSections.FindAsync(id) is { } h:
                return kind switch
                {
                    "section.title" => Text(h.Title, h.TitleEn, v => h.Title = v, v => h.TitleEn = v),
                    "section.subtitle" => Text(h.Subtitle, h.SubtitleEn, v => h.Subtitle = v, v => h.SubtitleEn = v, required: false, max: 250),
                    "section.button" => Text(h.ButtonLabel, h.ButtonLabelEn, v => h.ButtonLabel = v, v => h.ButtonLabelEn = v, required: false, max: 60),
                    "section.body" => Paragraphs(h.BodyHtml, h.BodyHtmlEn, v => h.BodyHtml = v, v => h.BodyHtmlEn = v),
                    _ => null
                };
            case "calendar" when await db.HiveCalendarEntries.FindAsync(id) is { } month:
                return kind switch
                {
                    "calendar.title" => Text(month.Title, month.TitleEn, v => month.Title = v, v => month.TitleEn = v),
                    "calendar.bees" => Paragraphs(month.WhatBeesDo, month.WhatBeesDoEn, v => month.WhatBeesDo = v, v => month.WhatBeesDoEn = v),
                    "calendar.keeper" => Paragraphs(month.WhatBeekeeperDoes, month.WhatBeekeeperDoesEn, v => month.WhatBeekeeperDoes = v, v => month.WhatBeekeeperDoesEn = v),
                    _ => null
                };
            case "highlight" when await db.HomeHighlights.FindAsync(id) is { } card:
                return kind switch
                {
                    "highlight.title" => Text(card.Title, card.TitleEn, v => card.Title = v, v => card.TitleEn = v),
                    "highlight.text" => Text(card.Text, card.TextEn, v => card.Text = v, v => card.TextEn = v, max: 600),
                    "highlight.button" => Text(card.ButtonLabel, card.ButtonLabelEn, v => card.ButtonLabel = v, v => card.ButtonLabelEn = v, max: 60),
                    _ => null
                };
            case "market" when await db.MarketEvents.FindAsync(id) is { } market:
                return kind switch
                {
                    "market.title" => new(market.Title, v => market.Title = v),
                    "market.hours" => new(market.Hours, v => market.Hours = v, Required: false),
                    "market.place" => new(market.Place, v => market.Place = v, Required: false),
                    _ => null
                };
            case "shop" when await db.SalePoints.FindAsync(id) is { } shop:
                return kind == "shop.city"
                    ? new(shop.City, v => shop.City = v)
                    : new(shop.Name, v => shop.Name = v);
            case "review" when await db.Testimonials.FindAsync(id) is { } review:
                return kind == "review.context"
                    ? new(review.Context, v => review.Context = v, Required: false)
                    : Text(review.Text, review.TextEn, v => review.Text = v, v => review.TextEn = v, max: 1000);
            case "post" when await db.Posts.FindAsync(id) is { } post:
                return kind == "post.summary"
                    ? Text(post.Summary, post.SummaryEn, v => post.Summary = v, v => post.SummaryEn = v, max: 600)
                    : Text(post.Title, post.TitleEn, v => post.Title = v, v => post.TitleEn = v);
            case "member" when await db.TeamMembers.FindAsync(id) is { } member:
                return kind switch
                {
                    "member.name" => new(member.Name, v => member.Name = v),
                    "member.role" => Text(member.Role, member.RoleEn, v => member.Role = v, v => member.RoleEn = v, required: false),
                    "member.bio" => Text(member.Bio, member.BioEn, v => member.Bio = v, v => member.BioEn = v, required: false, max: 1000),
                    _ => null
                };
            case "gallery":
                return await SettingAsync(db, HomeTexts.Gallery);
            case "value":
                return await SettingAsync(db, kind == "value.text" ? HomeTexts.ValueText(id) : HomeTexts.ValueTitle(id));
            case "idea":
                return await IdeaAsync(db, kind, (MarketingIdea)id);
            default:
                return null;
        }
    }

    private static Target? Paragraphs(string? french, string? english, Action<string> setFrench, Action<string> setEnglish)
    {
        var current = PlainParagraphs.Read(Pick(french, english));
        var set = IsEnglish ? setEnglish : setFrench;
        return current is null ? null : new(current, v => set(PlainParagraphs.Write(v)), Max: 4000);
    }

    private static async Task<Target?> SettingAsync(AppDbContext db, string key)
    {
        if (!HomeTexts.Exists(key)) return null;
        var settingKey = HomeTexts.SettingKey(key);
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == settingKey);
        var current = HomeTexts.Get(setting is null ? null : new Dictionary<string, string> { [settingKey] = setting.Value }, key);
        return new(current, v =>
        {
            if (setting is null) db.SiteSettings.Add(new SiteSetting { Key = settingKey, Value = v });
            else setting.Value = v;
        });
    }

    private static async Task<Target?> IdeaAsync(AppDbContext db, string kind, MarketingIdea idea)
    {
        var definition = MarketingIdeas.All.FirstOrDefault(d => d.Idea == idea);
        var key = MarketingIdeas.Key(idea);
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (definition is null || setting is null) return null;
        var content = MarketingIdeas.Read(setting.Value);
        void Keep() => setting.Value = System.Text.Json.JsonSerializer.Serialize(content);

        if (kind == "idea.body")
            return Text(content.Body, content.BodyEn, v => { content.Body = v; Keep(); }, v => { content.BodyEn = v; Keep(); }, required: false, max: 1500);

        var title = Pick(content.Title, content.TitleEn);
        return new(string.IsNullOrWhiteSpace(title) ? definition.DisplayTitle : title,
            v => { if (IsEnglish) content.TitleEn = v; else content.Title = v; Keep(); }, Max: 100);
    }

    private static LiveResult Refuse(string error) => new(false, error + " " + Pick("Rien n’a été enregistré.", "Nothing was saved."));

    private static LiveResult Stale() => Refuse(Pick(
        "Cette fiche a été modifiée ailleurs depuis l’ouverture de la page : rechargez-la.",
        "This item was changed elsewhere since the page was opened: reload it."));
}
