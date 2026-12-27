using System.Text.Json;

namespace GuysBee.Services;

/// <summary>Aperçu réservé à l'administrateur : le site affiche un brouillon sans rien enregistrer en base.</summary>
public static class MarketingPreview
{
    public const string Without = "sans";
    public const string Example = "exemple";
    public const string Draft = "saisie";

    public static void Store(ISession session, MarketingIdea idea, string view, MarketingIdeaContent content)
    {
        var copy = MarketingIdeas.Read(JsonSerializer.Serialize(content));
        copy.Enabled = true;
        session.SetString(SessionKey(idea, view), JsonSerializer.Serialize(copy));
    }

    /// <summary>Renvoie null lorsque la page n'est pas affichée en aperçu pour cette idée.</summary>
    public static MarketingIdeaContent? Read(HttpContext context, MarketingIdea idea)
    {
        var query = context.Request.Query;
        if (query["gbApercu"] != idea.ToString() || !context.User.IsInRole(DbInitializer.AdminRole)) return null;

        var view = query["gbVue"].ToString();
        if (view == Without) return new();
        return context.Session.GetString(SessionKey(idea, view)) is { } json ? MarketingIdeas.Read(json) : null;
    }

    private static string SessionKey(MarketingIdea idea, string view) => $"apercu.{idea}.{view}";
}
