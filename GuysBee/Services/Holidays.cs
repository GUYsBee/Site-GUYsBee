using System.Text.Json;
using System.Text.RegularExpressions;

namespace GuysBee.Services;

/// <summary>Couleurs d'une ambiance de fête, au format « #rrggbb ».</summary>
public record HolidayColors(string Dark, string Accent, string Paper, string Card, string Price, string PaperEnd = "");

public record HolidayTexts(string Headline, string Tagline, string Banner, string Invitation);

/// <summary>Fête prête à l'emploi, ou créée par l'apiculteur (avec son jour et son mois).</summary>
public record Holiday(
    string Id, string Name, string NameEn, string DateLabel, string DateLabelEn,
    HolidayColors Colors, string Motif, string Ornament, string GiftLabel, string GiftLabelEn,
    IReadOnlyList<HolidayTexts> Texts, IReadOnlyList<HolidayTexts> TextsEn,
    int Month = 0, int Day = 0, bool Custom = false)
{
    public DateOnly DateIn(int year) => Id switch
    {
        "mamies" => Holidays.Sunday(year, 3, 1),
        "paques" => Holidays.Easter(year),
        "meres" => Holidays.MothersDay(year),
        "peres" => Holidays.Sunday(year, 6, 3),
        _ => new DateOnly(year, Month, Math.Min(Day, DateTime.DaysInMonth(year, Month)))
    };

    public DateOnly NextDate(DateOnly today)
    {
        var date = DateIn(today.Year);
        return date < today ? DateIn(today.Year + 1) : date;
    }
}

public static partial class Holidays
{
    public static readonly string[] Motifs = ["sparkle", "star", "heart", "flower", "egg", "crepe", "lily", "bee", "leaf", "snow"];
    public static readonly string[] Ornaments = ["", "garland", "frame"];

    public static DateOnly Easter(int year)
    {
        int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4;
        int f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        return new DateOnly(year, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1);
    }

    /// <summary>Le énième dimanche du mois.</summary>
    public static DateOnly Sunday(int year, int month, int rank)
    {
        var first = new DateOnly(year, month, 1);
        return first.AddDays((7 - (int)first.DayOfWeek) % 7 + 7 * (rank - 1));
    }

    /// <summary>Dernier dimanche de mai, ou premier dimanche de juin quand c'est la Pentecôte.</summary>
    public static DateOnly MothersDay(int year)
    {
        var last = new DateOnly(year, 5, 31);
        last = last.AddDays(-(int)last.DayOfWeek);
        return last == Easter(year).AddDays(49) ? Sunday(year, 6, 1) : last;
    }

    /// <summary>Les fêtes dans l'ordre où elles arrivent à partir d'aujourd'hui.</summary>
    public static List<(Holiday Holiday, DateOnly Date, int Days)> Upcoming(IEnumerable<Holiday> holidays, DateOnly today) =>
        holidays.Select(h => (Holiday: h, Date: h.NextDate(today)))
            .OrderBy(x => x.Date)
            .Select(x => (x.Holiday, x.Date, x.Date.DayNumber - today.DayNumber))
            .ToList();

    public static string DaysText(int days) => days switch
    {
        0 => SiteText.Pick("c’est aujourd’hui !", "it’s today!"),
        1 => SiteText.Pick("c’est demain !", "it’s tomorrow!"),
        _ => SiteText.Pick($"dans {days} jours", $"in {days} days")
    };

    public static bool IsColor(string? value) => value is not null && HexColor().IsMatch(value);

    /// <summary>Vrai si les deux couleurs restent lisibles l'une sur l'autre (seuil WCAG AA).</summary>
    public static bool Readable(string first, string second)
    {
        static double Luminance(string hex)
        {
            static double Channel(int v)
            {
                var c = v / 255d;
                return c <= .03928 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
            }
            int At(int i) => Convert.ToInt32(hex.Substring(i, 2), 16);
            return .2126 * Channel(At(1)) + .7152 * Channel(At(3)) + .0722 * Channel(At(5));
        }
        double a = Luminance(first), b = Luminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05) >= 4.5;
    }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex HexColor();

    private static Holiday Fixed(string id, string name, string nameEn, string date, string dateEn, int month, int day,
        HolidayColors colors, string motif, string ornament, string gift, string giftEn, HolidayTexts[] fr, HolidayTexts[] en) =>
        new(id, name, nameEn, date, dateEn, colors, motif, ornament, gift, giftEn, fr, en, month, day);

    private static HolidayTexts T(string headline, string tagline, string banner, string invitation) =>
        new(headline, tagline, banner, invitation);

    public static readonly IReadOnlyList<Holiday> BuiltIn =
    [
        Fixed("nouvelan", "Nouvel An", "New Year", "1er janvier", "1 January", 1, 1,
            new("#17142f", "#e6c773", "#f8f4ea", "#ffffff", "#7a5a12", "#e9dfc4"), "sparkle", "garland", "Idée cadeau", "Gift idea",
            [
                T("Une année pleine de douceur", "Tous nos vœux du rucher", "Belle et douce année à tous !", "Merci pour votre fidélité !"),
                T("Nos vœux les plus sucrés", "Que votre année soit dorée comme le miel", "Bonne année !", "À très vite au marché !"),
                T("Bonne année depuis la ruche", "Les abeilles hivernent, le miel reste là", "Commencez l’année en douceur", "Commandez ou passez nous voir !")
            ],
            [
                T("A year full of sweetness", "Warm wishes from the apiary", "A sweet and happy New Year!", "Thank you for your loyalty!"),
                T("Our sweetest wishes", "May your year be as golden as honey", "Happy New Year!", "See you at the market!"),
                T("Happy New Year from the hive", "The bees rest, the honey stays", "Start the year the sweet way", "Order or come and see us!")
            ]),
        Fixed("chandeleur", "Chandeleur", "Candlemas", "2 février", "2 February", 2, 2,
            new("#5a3210", "#f2a93b", "#fff4e0", "#ffffff", "#9a4f08", "#fbdfae"), "crepe", "", "Pour vos crêpes", "For pancakes",
            [
                T("Chandeleur au miel", "Des crêpes et une cuillère de nos miels", "Chandeleur : des crêpes au miel !", "Faites le plein de miel pour vos crêpes !"),
                T("Faites sauter les crêpes !", "Notre miel, la touche qui change tout", "Le 2 février, c’est crêpes !", "Commandez avant la Chandeleur !"),
                T("Quel miel sur vos crêpes ?", "Doux acacia ou châtaignier corsé : à vous de choisir", "Crêpes et miel : le duo gourmand", "Venez goûter nos miels !")
            ],
            [
                T("Pancakes and honey", "A spoonful of our honey on every crêpe", "Pancake day: add some honey!", "Stock up on honey for your pancakes!"),
                T("Flip those pancakes!", "Our honey makes all the difference", "2 February is pancake day!", "Order before Candlemas!"),
                T("Which honey on your crêpes?", "Mild acacia or bold chestnut: your choice", "Pancakes and honey: a perfect match", "Come and taste our honey!")
            ]),
        Fixed("valentin", "Saint-Valentin", "Valentine’s Day", "14 février", "14 February", 2, 14,
            new("#6e0f2d", "#ff8fab", "#fff0f3", "#ffffff", "#b0163e", "#ffd6df"), "heart", "frame", "À offrir", "To give",
            [
                T("Offrez de la douceur", "Un pot de miel dit bien des choses", "Saint-Valentin : offrez de la douceur", "Une idée cadeau pour votre moitié ?"),
                T("Pour votre moitié", "Miels, baumes et moments au rucher", "Le 14 février, dites-le avec du miel", "Commandez avant le 14 février !"),
                T("Mon petit miel", "Des cadeaux doux, faits avec patience", "Pour ceux qu’on aime", "Passez nous voir pour un cadeau gourmand !")
            ],
            [
                T("Give something sweet", "A jar of honey says so much", "Valentine’s Day: give something sweet", "A gift idea for your other half?"),
                T("For your other half", "Honey, balms and days at the apiary", "Say it with honey on 14 February", "Order before 14 February!"),
                T("My sweet honey", "Gentle gifts, made with patience", "For the ones we love", "Come by for a tasty gift!")
            ]),
        Fixed("mamies", "Grands-mères", "Grandmothers", "début mars", "early March", 3, 1,
            new("#54355f", "#e9b8d0", "#fbf3f8", "#ffffff", "#83407a", "#ecdcee"), "flower", "", "Pour Mamie", "For Granny",
            [
                T("Pour toutes les grands-mères", "De la douceur pour celles qui en donnent tant", "Bonne fête à toutes les grands-mères !", "Une douceur à lui offrir ?"),
                T("Mamie, c’est pour toi", "Du miel pour le thé et les tartines", "Dimanche, on fête les mamies", "Préparez votre cadeau dès maintenant !"),
                T("Le goûter comme chez mamie", "Tartines de miel et bons souvenirs", "Un cadeau gourmand pour mamie", "Venez choisir son miel préféré !")
            ],
            [
                T("For all grandmothers", "Sweetness for those who give so much", "Happy day to all grandmothers!", "A sweet treat for her?"),
                T("Granny, this is for you", "Honey for tea and toast", "On Sunday we celebrate grannies", "Get your gift ready now!"),
                T("Teatime like at Granny’s", "Honey on toast and fond memories", "A tasty gift for Granny", "Come and pick her favourite honey!")
            ]),
        new("paques", "Pâques", "Easter", "mars ou avril", "March or April",
            new("#2f5d50", "#ffd35c", "#fdf8e7", "#ffffff", "#2f6b55", "#dff0d8"), "egg", "garland", "Dans le panier", "In the basket",
            [
                T("Joyeuses Pâques au rucher", "Le printemps est là, les abeilles aussi", "Joyeuses Pâques !", "Commandez pour votre table de Pâques !"),
                T("Le printemps dans votre panier", "Miels et douceurs de saison", "Pâques : remplissez vos paniers", "Retrouvez-nous au marché !"),
                T("Douceurs de Pâques", "Un pot de miel dans le panier des grands", "La chasse aux douceurs est ouverte !", "Passez nous voir !")
            ],
            [
                T("Happy Easter from the apiary", "Spring is here, and so are the bees", "Happy Easter!", "Order for your Easter table!"),
                T("Spring in your basket", "Seasonal honey and treats", "Easter: fill your baskets", "Find us at the market!"),
                T("Easter treats", "A jar of honey for grown-up baskets", "The sweet hunt is on!", "Come and see us!")
            ]),
        Fixed("muguet", "1er Mai", "May Day", "1er mai", "1 May", 5, 1,
            new("#1e4d2b", "#b7dd7a", "#f6fbf1", "#ffffff", "#2e6b34", "#e0f0d2"), "lily", "", "À offrir", "To give",
            [
                T("Un brin de bonheur", "Le printemps bourdonne dans nos ruches", "Un brin de bonheur pour le 1er Mai", "Belle fête du 1er Mai !"),
                T("Le mois des fleurs commence", "Nos abeilles butinent à plein", "Joli mois de mai !", "Venez découvrir nos ruches !"),
                T("Porte-bonheur du jardin", "Du muguet et du miel", "1er Mai : que du bonheur !", "À très bientôt !")
            ],
            [
                T("A sprig of happiness", "Spring is buzzing in our hives", "A sprig of happiness for May Day", "Happy May Day!"),
                T("The month of flowers begins", "Our bees are busy foraging", "Hello, lovely May!", "Come and discover our hives!"),
                T("Lucky charms from the garden", "Lily of the valley and honey", "May Day: all the best!", "See you soon!")
            ]),
        Fixed("abeilles", "Journée des abeilles", "World Bee Day", "20 mai", "20 May", 5, 20,
            new("#1c1a12", "#ffc914", "#f3f8e4", "#ffffff", "#7a5b00", "#ffe9a0"), "bee", "", "Coup de cœur", "Favourite",
            [
                T("Célébrons les abeilles", "Sans elles, moins de fleurs et moins de fruits", "20 mai : Journée mondiale des abeilles", "Venez les rencontrer au rucher !"),
                T("Merci les abeilles !", "Petites, mais indispensables", "Aujourd’hui, on fête les abeilles", "Parrainez une ruche à leurs côtés !"),
                T("Dans le secret de la ruche", "Visitez, observez, goûtez", "Curieux de miel ? Venez nous voir", "Réservez votre visite au rucher !")
            ],
            [
                T("Let’s celebrate bees", "Without them, fewer flowers and fruit", "20 May: World Bee Day", "Come and meet them at the apiary!"),
                T("Thank you, bees!", "Small, yet essential", "Today we celebrate bees", "Sponsor a hive and stand by them!"),
                T("Inside the hive", "Visit, watch, taste", "Curious about honey? Come and see", "Book your apiary visit!")
            ]),
        new("meres", "Fête des mères", "Mother’s Day", "fin mai ou début juin", "late May or early June",
            new("#7a2348", "#ffb3a7", "#fff6f2", "#ffffff", "#a92f5b", "#ffe0d8"), "flower", "frame", "Pour Maman", "For Mum",
            [
                T("Pour toutes les mamans", "La douceur naturelle à offrir", "Bonne fête Maman !", "Une idée cadeau pour elle ?"),
                T("Maman mérite de la douceur", "Miels, baumes et moments au rucher", "Fête des mères : offrez du doux", "Commandez avant dimanche !"),
                T("Merci Maman", "Un cadeau vrai, venu de la ruche", "À la plus douce des mamans", "Passez nous voir pour un cadeau !")
            ],
            [
                T("For all mums", "Natural sweetness to give", "Happy Mother’s Day!", "A gift idea for her?"),
                T("Mum deserves something sweet", "Honey, balms and days at the apiary", "Mother’s Day: give something sweet", "Order before Sunday!"),
                T("Thank you, Mum", "A genuine gift, straight from the hive", "To the sweetest mum", "Come by for a gift!")
            ]),
        new("peres", "Fête des pères", "Father’s Day", "mi-juin", "mid-June",
            new("#16324f", "#e0a84e", "#eef3f8", "#ffffff", "#1f4e79", "#d6e2ee"), "star", "", "Pour Papa", "For Dad",
            [
                T("Pour tous les papas", "Du caractère et du miel", "Bonne fête Papa !", "Une idée cadeau pour lui ?"),
                T("Papa aime le miel ?", "Châtaignier corsé ou montagne parfumée", "Fête des pères : du goût et du caractère", "Commandez avant dimanche !"),
                T("Offrez-lui une ruche", "Parrainage et visite au rucher : un cadeau unique", "Un cadeau qui bourdonne pour Papa", "Réservez son cadeau !")
            ],
            [
                T("For all dads", "Character and honey", "Happy Father’s Day!", "A gift idea for him?"),
                T("Does Dad love honey?", "Bold chestnut or fragrant mountain", "Father’s Day: full of flavour", "Order before Sunday!"),
                T("Give him a hive", "Sponsorship and apiary visit: a unique gift", "A buzzing gift for Dad", "Book his gift!")
            ]),
        Fixed("halloween", "Halloween", "Halloween", "31 octobre", "31 October", 10, 31,
            new("#2b1638", "#ff8c1a", "#fff1e0", "#fffaf3", "#a34700", "#f9d3a5"), "leaf", "", "De saison", "In season",
            [
                T("Douceurs d’automne", "Le miel de châtaignier à l’honneur", "Un automne doux comme le miel", "Faites vos réserves pour l’hiver !"),
                T("Pas de sorts, que du miel", "Des bonbons ? Nos miels sont bien meilleurs", "Des douceurs ou des frissons ?", "Venez goûter, si vous osez !"),
                T("La ruche prépare l’hiver", "Récoltes d’automne et soirées au chaud", "Miel, thé et soirées au chaud", "Commandez votre miel d’automne !")
            ],
            [
                T("Autumn treats", "Chestnut honey takes centre stage", "An autumn as sweet as honey", "Stock up for winter!"),
                T("No tricks, just honey", "Sweets? Our honey is much better", "Treats or shivers?", "Come and taste, if you dare!"),
                T("The hive gets ready for winter", "Autumn harvests and cosy evenings", "Honey, tea and cosy evenings", "Order your autumn honey!")
            ]),
        Fixed("noel", "Noël", "Christmas", "25 décembre", "25 December", 12, 25,
            new("#0f3d2e", "#e8c36a", "#fbf6ee", "#ffffff", "#a3181f", "#e6efe4"), "snow", "garland", "Idée cadeau", "Gift idea",
            [
                T("Noël au goût de miel", "Des cadeaux vrais, venus de la ruche", "Joyeux Noël ! Offrez du miel", "Commandez vos cadeaux de Noël !"),
                T("Des cadeaux qui ont du goût", "Miels, baumes et parrainage de ruche", "Idées cadeaux de Noël", "Passez nous voir avant les fêtes !"),
                T("Joyeuses fêtes", "La douceur de nos abeilles sur votre table", "Joyeuses fêtes à tous !", "Belles fêtes et à très vite !")
            ],
            [
                T("A honey Christmas", "Genuine gifts from the hive", "Merry Christmas! Give honey", "Order your Christmas gifts!"),
                T("Gifts with real taste", "Honey, balms and hive sponsorship", "Christmas gift ideas", "Come and see us before the holidays!"),
                T("Season’s greetings", "Our bees’ sweetness on your table", "Happy holidays to all!", "Enjoy the holidays and see you soon!")
            ])
    ];
}

/// <summary>Ambiance de fête affichée sur le site public pendant une période.</summary>
public record SiteHoliday(
    string Id, string Name, string NameEn, DateOnly Start, DateOnly End,
    string Banner, string BannerEn, string Dark, string Accent, string Paper)
{
    public const string Key = "site.holiday";

    public bool IsActive(DateOnly date) => date >= Start && date <= End;

    public static SiteHoliday? Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var h = JsonSerializer.Deserialize<SiteHoliday>(json, JsonSerializerOptions.Web);
            return h is not null && Holidays.IsColor(h.Dark) && Holidays.IsColor(h.Accent) && Holidays.IsColor(h.Paper) ? h : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Couleurs du site pendant la fête ; une couleur illisible est ignorée.</summary>
    public string CssVariables()
    {
        var css = $"--gb-brown: {Dark}; --gb-black: {Dark};";
        if (Holidays.Readable(Dark, Accent))
            css += $" --gb-amber: {Accent}; --gb-sun: {Accent}; --gb-honey: linear-gradient(135deg, {Accent}, {Accent});";
        if (Holidays.Readable(Dark, Paper))
            css += $" --gb-paper: {Paper};";
        return css;
    }

    public AnnouncementView? Announcement()
    {
        var message = SiteText.Pick(Banner, BannerEn);
        if (string.IsNullOrWhiteSpace(message)) return null;
        var version = $"h-{Id}-{Start:yyyyMMdd}-{Banner.Length}";
        return new AnnouncementView(SiteText.Pick(Name, NameEn), message, "/Produits",
            SiteText.Pick("Voir nos produits", "See our products"), "info", "bandeau", true, 30, 0, version);
    }
}
