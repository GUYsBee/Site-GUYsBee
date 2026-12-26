namespace GuysBee.Data.Entities;

/// <summary>Carte « à la une » de l'accueil (parrainage, visites, mariages...).</summary>
public class HomeHighlight
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? TitleEn { get; set; }
    public string Text { get; set; } = "";
    public string? TextEn { get; set; }
    public string ButtonLabel { get; set; } = "";
    public string? ButtonLabelEn { get; set; }
    public string Url { get; set; } = "";
    public int? MediaId { get; set; }
    public MediaAsset? Media { get; set; }
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }
}

/// <summary>Avis d'un client, publié seulement avec son accord.</summary>
public class Testimonial
{
    public int Id { get; set; }
    public string Author { get; set; } = "";
    /// <summary>Ex. « Client au marché de Monplaisir ».</summary>
    public string? Context { get; set; }
    public string Text { get; set; } = "";
    public string? TextEn { get; set; }
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    public bool HasConsent { get; set; }
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Bandeau qui revient chaque année entre deux dates (jour et mois).</summary>
public class SeasonalMessage
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? TitleEn { get; set; }
    public string Message { get; set; } = "";
    public string? MessageEn { get; set; }
    public string? LinkUrl { get; set; }
    public string? LinkLabel { get; set; }
    public string? LinkLabelEn { get; set; }
    public int StartMonth { get; set; } = 1;
    public int StartDay { get; set; } = 1;
    public int EndMonth { get; set; } = 12;
    public int EndDay { get; set; } = 31;
    public bool IsActive { get; set; } = true;
}

public enum ProductBadge
{
    /// <summary>« Derniers pots » s'affiche tout seul quand le stock est faible.</summary>
    Auto = 0,
    None = 1,
    NewHarvest = 2,
    Favorite = 3,
    LastJars = 4
}
