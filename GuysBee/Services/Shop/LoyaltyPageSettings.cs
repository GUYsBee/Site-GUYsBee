using System.ComponentModel.DataAnnotations;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services.Shop;

public sealed class LoyaltyPageSettings
{
    public const string HeroBlock = "hero";
    public const string ProgressBlock = "progress";
    public const string GiftsBlock = "gifts";
    public const string GameBlock = "game";

    [StringLength(1)] public string HeroPosition { get; set; } = "1";
    [StringLength(1)] public string ProgressPosition { get; set; } = "2";
    [StringLength(1)] public string GiftsPosition { get; set; } = "3";
    [StringLength(1)] public string GamePosition { get; set; } = "4";
    [StringLength(150)] public string Kicker { get; set; } = "Merci de revenir au rucher";
    [StringLength(150)] public string KickerEn { get; set; } = "Thank you for returning to the apiary";
    [StringLength(80)] public string ProductsButton { get; set; } = "Découvrir les produits";
    [StringLength(80)] public string ProductsButtonEn { get; set; } = "Browse the products";
    [StringLength(200)] public string ProductsUrl { get; set; } = "/Produits";
    [StringLength(80)] public string AccountButton { get; set; } = "Voir mon avancement";
    [StringLength(80)] public string AccountButtonEn { get; set; } = "View my progress";
    [StringLength(80)] public string SignInButton { get; set; } = "Me connecter";
    [StringLength(80)] public string SignInButtonEn { get; set; } = "Sign in";
    [StringLength(120)] public string ProgressTitle { get; set; } = "Votre progression";
    [StringLength(120)] public string ProgressTitleEn { get; set; } = "Your progress";
    [StringLength(120)] public string GiftsKicker { get; set; } = "Les cadeaux du programme";
    [StringLength(120)] public string GiftsKickerEn { get; set; } = "Programme gifts";
    [StringLength(180)] public string GiftsTitle { get; set; } = "À chaque palier, une petite attention";
    [StringLength(180)] public string GiftsTitleEn { get; set; } = "A little gift at each tier";
    [StringLength(120)] public string OrderGroupTitle { get; set; } = "Sur une commande";
    [StringLength(120)] public string OrderGroupTitleEn { get; set; } = "On a single order";
    [StringLength(2000)] public string OrderGroupText { get; set; } = "Chaque cadeau du panier en cours est offert lorsque son montant est atteint.";
    [StringLength(2000)] public string OrderGroupTextEn { get; set; } = "Each gift for the current basket is awarded when its amount is reached.";
    [StringLength(120)] public string TotalGroupTitle { get; set; } = "Au fil de vos commandes";
    [StringLength(120)] public string TotalGroupTitleEn { get; set; } = "Across your orders";
    [StringLength(2000)] public string TotalGroupText { get; set; } = "Vos achats payés et le panier en cours se cumulent. Chaque cadeau est remis une fois par cycle.";
    [StringLength(2000)] public string TotalGroupTextEn { get; set; } = "Your paid purchases and current basket add up. Each gift is awarded once per cycle.";
    [StringLength(120)] public string GameKicker { get; set; } = "La mission du rucher";
    [StringLength(120)] public string GameKickerEn { get; set; } = "The apiary mission";
    [StringLength(180)] public string GameTitle { get; set; } = "Faites avancer votre abeille";
    [StringLength(180)] public string GameTitleEn { get; set; } = "Help your bee move forward";
    [StringLength(2000)] public string GameIntro { get; set; } = "À chaque commande, votre abeille butine, rejoint une nouvelle ruche et s’approche du prochain cadeau.";
    [StringLength(2000)] public string GameIntroEn { get; set; } = "With every order, your bee forages, reaches a new hive and gets closer to the next gift.";
    [StringLength(80)] public string Step1Badge { get; set; } = "Mission 1";
    [StringLength(80)] public string Step1BadgeEn { get; set; } = "Mission 1";
    [StringLength(120)] public string Step1Title { get; set; } = "Rejoignez l’essaim";
    [StringLength(120)] public string Step1TitleEn { get; set; } = "Join the swarm";
    [StringLength(2000)] public string Step1Text { get; set; } = "Créez votre compte : vos commandes payées sont rattachées à votre profil.";
    [StringLength(2000)] public string Step1TextEn { get; set; } = "Create your account so your paid orders are linked to your profile.";
    [StringLength(80)] public string Step2Badge { get; set; } = "Mission 2";
    [StringLength(80)] public string Step2BadgeEn { get; set; } = "Mission 2";
    [StringLength(120)] public string Step2Title { get; set; } = "Butinez et progressez";
    [StringLength(120)] public string Step2TitleEn { get; set; } = "Forage and progress";
    [StringLength(2000)] public string Step2Text { get; set; } = "Ajoutez vos produits au panier : le rucher montre les paliers déjà atteints.";
    [StringLength(2000)] public string Step2TextEn { get; set; } = "Add your products to the basket: the apiary shows the tiers already reached.";
    [StringLength(80)] public string Step3Badge { get; set; } = "Mission 3";
    [StringLength(80)] public string Step3BadgeEn { get; set; } = "Mission 3";
    [StringLength(120)] public string Step3Title { get; set; } = "Ouvrez le cadeau";
    [StringLength(120)] public string Step3TitleEn { get; set; } = "Open the gift";
    [StringLength(2000)] public string Step3Text { get; set; } = "Validez votre commande : les récompenses débloquées sont ajoutées sans frais supplémentaires.";
    [StringLength(2000)] public string Step3TextEn { get; set; } = "Place your order: unlocked rewards are added at no extra cost.";

    public IReadOnlyList<string> OrderedBlocks()
    {
        var blocks = new[]
        {
            (HeroBlock, Position(HeroPosition, 1), 1),
            (ProgressBlock, Position(ProgressPosition, 2), 2),
            (GiftsBlock, Position(GiftsPosition, 3), 3),
            (GameBlock, Position(GamePosition, 4), 4)
        };
        return blocks.OrderBy(item => item.Item2).ThenBy(item => item.Item3)
            .Select(item => item.Item1).ToArray();
    }

    public bool HasValidBlockOrder()
    {
        var positions = new[] { HeroPosition, ProgressPosition, GiftsPosition, GamePosition };
        return positions.All(value => Position(value, 0) is >= 1 and <= 4)
            && positions.Distinct(StringComparer.Ordinal).Count() == 4;
    }

    private static int Position(string? value, int fallback) =>
        int.TryParse(value, out var position) ? position : fallback;

    public static async Task<LoyaltyPageSettings> LoadAsync(AppDbContext db)
    {
        var config = new LoyaltyPageSettings();
        var settings = await db.SiteSettings.AsNoTracking()
            .Where(s => s.Key.StartsWith(Prefix))
            .ToDictionaryAsync(s => s.Key, s => s.Value);
        foreach (var property in typeof(LoyaltyPageSettings).GetProperties())
        {
            if (property.CanWrite && settings.TryGetValue(Prefix + property.Name, out var value))
                property.SetValue(config, value);
        }
        return config;
    }

    public static async Task SaveAsync(AppDbContext db, LoyaltyPageSettings config)
    {
        var values = typeof(LoyaltyPageSettings).GetProperties()
            .Where(p => p.CanRead && p.CanWrite && p.PropertyType == typeof(string))
            .ToDictionary(p => Prefix + p.Name, p => (p.GetValue(config) as string)?.Trim() ?? "");
        var existing = await db.SiteSettings.Where(s => values.Keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var setting)) setting.Value = value;
            else db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        }
        await db.SaveChangesAsync();
    }

    private const string Prefix = "loyalty.page.";
}
