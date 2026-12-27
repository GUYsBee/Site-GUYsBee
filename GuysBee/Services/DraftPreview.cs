namespace GuysBee.Services;

/// <summary>Permet à l'administrateur connecté de voir une fiche non publiée avant de la mettre en ligne.</summary>
public static class DraftPreview
{
    public const string Query = "gbApercu";

    public static bool Requested(HttpContext context) =>
        context.Request.Query[Query] == "1" && context.User.IsInRole(DbInitializer.AdminRole);
}
