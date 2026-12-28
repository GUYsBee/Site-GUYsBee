using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GuysBee.Services;

public sealed class SchoolProposal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public bool IsVisible { get; set; } = true;
    public string Kicker { get; set; } = "";
    public string KickerEn { get; set; } = "";
    public string Title { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string Lead { get; set; } = "";
    public string LeadEn { get; set; } = "";
    public string Points { get; set; } = "";
    public string PointsEn { get; set; } = "";
    public string ContactTitle { get; set; } = "";
    public string ContactTitleEn { get; set; } = "";
    public string ContactText { get; set; } = "";
    public string ContactTextEn { get; set; } = "";
    public string ButtonLabel { get; set; } = "";
    public string ButtonLabelEn { get; set; } = "";
    public string ButtonUrl { get; set; } = "";
}

public static class SchoolProposals
{
    private const string CollectionKey = "animations.schoolProposals";
    private const string LegacyPrefix = "animations.school.";

    public static async Task<List<SchoolProposal>> LoadAsync(AppDbContext db)
    {
        var serialized = await db.SiteSettings.AsNoTracking()
            .Where(s => s.Key == CollectionKey)
            .Select(s => s.Value)
            .SingleOrDefaultAsync();
        if (serialized is not null)
            return Normalize(JsonSerializer.Deserialize<List<SchoolProposal>>(serialized) ?? []);

        var values = await db.SiteSettings.AsNoTracking()
            .Where(s => s.Key.StartsWith(LegacyPrefix))
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        string Value(string name, string fallback) =>
            values.TryGetValue(LegacyPrefix + name, out var value) ? value : fallback;

        return [new SchoolProposal
        {
            IsVisible = Value("visible", "1") == "1",
            Kicker = Value("kicker", "Une proposition pour les classes"),
            KickerEn = Value("kickerEn", "A proposal for schools"),
            Title = Value("title", "Faites découvrir le monde des abeilles à votre classe"),
            TitleEn = Value("titleEn", "Let your pupils discover the world of bees"),
            Lead = Value("lead", "L’animation est adaptée au niveau des élèves, à votre projet pédagogique et à la taille du groupe."),
            LeadEn = Value("leadEn", "A session can be tailored to the pupils' age, your teaching project and the size of the group."),
            Points = Value("points", "Le rôle des abeilles et la vie d’une colonie\nLe matériel du rucher et le métier d’apiculteur\nObservation, questions et échanges avec l’apiculteur"),
            PointsEn = Value("pointsEn", "The role of bees and life inside a colony\nA look at the beekeeper's equipment and work\nObservation, questions and an exchange with the beekeeper"),
            ContactTitle = Value("contactTitle", "Groupes scolaires"),
            ContactTitleEn = Value("contactTitleEn", "School groups"),
            ContactText = Value("contactText", "Indiquez-nous le niveau de la classe, l’effectif et la période souhaitée."),
            ContactTextEn = Value("contactTextEn", "Tell us the class level, group size and preferred period."),
            ButtonLabel = Value("buttonLabel", "Proposer une animation à ma classe"),
            ButtonLabelEn = Value("buttonLabelEn", "Request a school workshop"),
            ButtonUrl = Value("buttonUrl", "/Contact?subject=Animation%20pour%20une%20classe")
        }];
    }

    public static SchoolProposal CreateNew() => new()
    {
        IsVisible = false,
        Kicker = "Une proposition sur mesure",
        Title = "Nouvelle proposition",
        Lead = "Décrivez ici le public concerné et le contenu de cette proposition.",
        Points = "Premier point abordé\nDeuxième point abordé",
        ContactTitle = "Parlons de votre projet",
        ContactText = "Indiquez-nous votre groupe, vos envies et la période souhaitée.",
        ButtonLabel = "Nous contacter",
        ButtonUrl = "/Contact"
    };

    public static async Task SaveAsync(AppDbContext db, IReadOnlyList<SchoolProposal> proposals)
    {
        var normalized = Normalize(proposals);
        var value = JsonSerializer.Serialize(normalized);
        var setting = await db.SiteSettings.SingleOrDefaultAsync(s => s.Key == CollectionKey);
        if (setting is null)
        {
            db.SiteSettings.Add(new SiteSetting { Key = CollectionKey, Value = value });
        }
        else
        {
            setting.Value = value;
        }
        await db.SaveChangesAsync();
    }

    public static IReadOnlyList<string> Lines(string? value) => string.IsNullOrWhiteSpace(value)
        ? []
        : value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static void Clean(SchoolProposal proposal, IHtmlCleaner? cleaner = null)
    {
        static string Text(string? value) => value?.Trim() ?? "";
        proposal.Kicker = Text(proposal.Kicker);
        proposal.KickerEn = Text(proposal.KickerEn);
        proposal.Title = Text(proposal.Title);
        proposal.TitleEn = Text(proposal.TitleEn);
        proposal.Lead = cleaner?.Clean(proposal.Lead) ?? Text(proposal.Lead);
        proposal.LeadEn = cleaner?.Clean(proposal.LeadEn) ?? Text(proposal.LeadEn);
        proposal.Points = CleanLines(proposal.Points);
        proposal.PointsEn = CleanLines(proposal.PointsEn);
        proposal.ContactTitle = Text(proposal.ContactTitle);
        proposal.ContactTitleEn = Text(proposal.ContactTitleEn);
        proposal.ContactText = cleaner?.Clean(proposal.ContactText) ?? Text(proposal.ContactText);
        proposal.ContactTextEn = cleaner?.Clean(proposal.ContactTextEn) ?? Text(proposal.ContactTextEn);
        proposal.ButtonLabel = Text(proposal.ButtonLabel);
        proposal.ButtonLabelEn = Text(proposal.ButtonLabelEn);
        proposal.ButtonUrl = Text(proposal.ButtonUrl);
    }

    private static List<SchoolProposal> Normalize(IReadOnlyList<SchoolProposal> proposals)
    {
        var ids = new HashSet<Guid>();
        var normalized = proposals.ToList();
        foreach (var proposal in normalized)
        {
            if (proposal.Id == Guid.Empty || !ids.Add(proposal.Id))
            {
                do proposal.Id = Guid.NewGuid();
                while (!ids.Add(proposal.Id));
            }
            Clean(proposal);
        }
        return normalized;
    }

    private static string CleanLines(string? value) => string.Join('\n', Lines(value));
}
