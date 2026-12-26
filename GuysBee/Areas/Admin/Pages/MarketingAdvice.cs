using GuysBee.Data;
using GuysBee.Services;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages;

public record MarketingTask(string Text, string Page);

/// <summary>Conseil du mois et points à soigner, affichés sur le tableau de bord.</summary>
public static class MarketingAdvice
{
    public static (string Tip, string Page, string Action) Month(int month) => month switch
    {
        1 => (SiteText.Pick("Janvier : proposez le parrainage à offrir et préparez vos étiquettes de printemps.", "January: push gift sponsorships and prepare spring labels."), "/Parrainage/Index", SiteText.Pick("Revoir le parrainage", "Review sponsorship")),
        2 => (SiteText.Pick("Février : ouvrez les dates d’animations du printemps.", "February: open the spring workshop dates."), "/Animations/Index", SiteText.Pick("Ajouter des dates", "Add dates")),
        3 => (SiteText.Pick("Mars : la saison des mariages approche, montrez vos petits pots.", "March: wedding season is coming, show your little jars."), "/Prestations/Index", SiteText.Pick("Soigner les prestations", "Polish your services")),
        4 => (SiteText.Pick("Avril : photographiez la floraison et publiez une actualité.", "April: photograph the blossom and publish a post."), "/Actualites/Index", SiteText.Pick("Écrire une nouvelle", "Write a post")),
        5 => (SiteText.Pick("Mai : préparez la fête des mères avec une offre ou un coffret.", "May: plan Mother’s Day with an offer or gift set."), "/Promotions/Index", SiteText.Pick("Créer une offre", "Create an offer")),
        6 => (SiteText.Pick("Juin : annoncez la récolte et mettez l’étiquette « Nouvelle récolte ».", "June: announce the harvest and add the ‘New harvest’ label."), "/Miels/Index", SiteText.Pick("Étiqueter les miels", "Label your honey")),
        7 => (SiteText.Pick("Juillet : les familles sont en vacances, mettez les visites en avant.", "July: families are on holiday, highlight visits."), "/Animations/Index", SiteText.Pick("Vérifier les dates", "Check the dates")),
        8 => (SiteText.Pick("Août : notez les compliments entendus au marché, avec l’accord des clients.", "August: note compliments heard at the market, with permission."), "/Avis/Index", SiteText.Pick("Ajouter un avis", "Add a review")),
        9 => (SiteText.Pick("Septembre : c’est la rentrée, rappelez vos marchés de la semaine.", "September: back to school, remind people of your markets."), "/Marches/Index", SiteText.Pick("Vérifier l’agenda", "Check the calendar")),
        10 => (SiteText.Pick("Octobre : composez vos coffrets de fin d’année dans « Idées cadeaux ».", "October: build your festive gift sets in ‘Gift ideas’."), "/Miels/Index", SiteText.Pick("Créer un coffret", "Create a gift set")),
        11 => (SiteText.Pick("Novembre : mettez les idées cadeaux à la une.", "November: put gift ideas up front."), "/MisesEnAvant/Index", SiteText.Pick("Changer une carte", "Change a card")),
        _ => (SiteText.Pick("Décembre : racontez l’hivernage et souhaitez de bonnes fêtes.", "December: tell how the bees overwinter and send season’s greetings."), "/Actualites/Index", SiteText.Pick("Écrire une nouvelle", "Write a post"))
    };

    public static async Task<List<MarketingTask>> PendingAsync(AppDbContext db)
    {
        var tasks = new List<MarketingTask>();
        var products = await db.Products.AsNoTracking().Include(p => p.Variants).Where(p => p.IsActive).ToListAsync();

        var noSize = products.Where(p => !p.Variants.Any(v => v.IsActive)).Select(p => p.Name).ToList();
        if (noSize.Count > 0)
            tasks.Add(new(SiteText.Pick($"Mettre en vente (activer ou ajouter un pot, avec son prix et son stock) : {string.Join(", ", noSize)}.", $"Put on sale (enable or add a size, with price and stock): {string.Join(", ", noSize)}."), "/Miels/Index"));

        var noPhoto = products.Where(p => p.MainMediaId == null).Select(p => p.Name).ToList();
        if (noPhoto.Count > 0)
            tasks.Add(new(SiteText.Pick($"Ajouter une photo : {string.Join(", ", noPhoto)}.", $"Add a photo: {string.Join(", ", noPhoto)}."), "/Miels/Index"));

        var facebook = await db.SiteSettings.Where(s => s.Key == "social.facebook").Select(s => s.Value).FirstOrDefaultAsync();
        if (!string.IsNullOrWhiteSpace(facebook) && !TextTools.IsWebAddress(facebook))
            tasks.Add(new(SiteText.Pick("Corriger le lien Facebook (adresse complète https://…). Il est masqué pour l’instant.", "Fix the Facebook link (full https:// address). It is hidden for now."), "/Reglages/Index"));

        if (await db.ContentPages.AnyAsync(p => (p.Key == "cgv" || p.Key == "mentions-legales" || p.Key == "confidentialite")
                && (p.BodyHtml.Contains("Modèle à") || p.BodyHtml.Contains("À compléter") || p.BodyHtml.Contains("à compléter"))))
            tasks.Add(new(SiteText.Pick("Compléter les pages légales avant de vendre en ligne.", "Complete the legal pages before selling online."), "/Textes/Index"));

        if (await db.ContentPages.AnyAsync(p => p.Key == "histoire" && p.BodyHtml.Contains("chaque récolte a son goût")))
            tasks.Add(new(SiteText.Pick("Raconter votre histoire avec vos mots sur la page « L’exploitation ».", "Tell your story in your own words on ‘The farm’ page."), "/Textes/Index"));

        if (!await db.TeamMembers.AnyAsync(m => m.IsVisible))
            tasks.Add(new(SiteText.Pick("Présenter l’équipe avec une photo.", "Introduce the team with a photo."), "/Equipe/Index"));

        if (!await db.Testimonials.AnyAsync(t => t.IsVisible && t.HasConsent))
            tasks.Add(new(SiteText.Pick("Ajouter un premier avis client.", "Add a first customer review."), "/Avis/Index"));

        if (!await db.Posts.AnyAsync(p => p.IsPublished))
            tasks.Add(new(SiteText.Pick("Publier une première actualité.", "Publish a first news post."), "/Actualites/Index"));

        if (!await db.Products.AnyAsync(p => p.IsActive && p.Category!.Slug == MarketingSeeder.GiftRangeSlug))
            tasks.Add(new(SiteText.Pick("Créer un premier coffret dans la gamme « Idées cadeaux ».", "Create a first gift set in the ‘Gift ideas’ range."), "/Miels/Index"));

        return tasks;
    }
}
