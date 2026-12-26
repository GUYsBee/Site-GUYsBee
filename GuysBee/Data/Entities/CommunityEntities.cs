namespace GuysBee.Data.Entities;

/// <summary>Personne de l'exploitation, présentée avec sa photo sur le site.</summary>
public class TeamMember
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string? RoleEn { get; set; }
    public string Bio { get; set; } = "";
    public string? BioEn { get; set; }
    public int? MediaId { get; set; }
    public MediaAsset? Media { get; set; }
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }
}

public class NewsletterSubscriber
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string Language { get; set; } = "fr";
    public DateTime ConsentUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UnsubscribedUtc { get; set; }
}
