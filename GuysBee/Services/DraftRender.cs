using GuysBee.Data;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace GuysBee.Services;

/// <summary>
/// « Prévisualiser » des fenêtres de modification : le véritable enregistrement s'exécute dans une transaction,
/// la page publique est rendue avec ces valeurs, puis tout est annulé.
/// </summary>
public static class DraftRender
{
    public const string Header = "X-GB-Apercu";
    public const string ErrorHeader = "X-GB-Apercu-Erreur";

    /// <summary>Adresse à montrer, quand elle n'est connue qu'après l'enregistrement.</summary>
    public const string TargetKey = "gb-apercu-adresse";

    /// <summary>Bandeau de saison à montrer même hors de sa période.</summary>
    public const string SeasonKey = "gb-apercu-saison";

    public static IApplicationBuilder UseDraftRender(this IApplicationBuilder app) => app.Use(InvokeAsync);

    private static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (!HttpMethods.IsPost(request.Method) || !request.Headers.TryGetValue(Header, out var requested))
        {
            await next(context);
            return;
        }

        // Seuls les enregistrements de l'administration sont prévisualisables, sans fichier (rien n'est écrit sur le disque).
        var target = requested.ToString();
        if (!IsSave(request)
            || !IsPublicPage(target)
            || (request.HasFormContentType && (await request.ReadFormAsync()).Files.Any(f => f.Length > 0)))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        var db = context.RequestServices.GetRequiredService<AppDbContext>();
        var output = context.Response.Body;
        await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
        try
        {
            using var discarded = new MemoryStream();
            context.Response.Body = discarded;
            await next(context);

            var status = context.Response.StatusCode;
            var location = context.Response.Headers.Location.ToString();
            var tempData = context.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(context);
            var error = tempData.Peek("Error") as string;
            tempData.Clear();
            context.Response.Headers.Clear();
            context.Response.Body = output;

            if (status != StatusCodes.Status302Found || location.Contains("/Admin/Login", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = status == StatusCodes.Status200OK ? StatusCodes.Status422UnprocessableEntity : StatusCodes.Status400BadRequest;
                if (error is not null) context.Response.Headers[ErrorHeader] = Uri.EscapeDataString(error);
                return;
            }

            var address = context.Items[TargetKey] as string ?? target;
            var season = context.Items[SeasonKey];
            context.Items.Clear();
            if (season is not null) context.Items[SeasonKey] = season;

            var query = address.IndexOf('?');
            context.SetEndpoint(null);
            request.RouteValues.Clear();
            context.Features.Set<IFormFeature>(new FormFeature(FormCollection.Empty));
            request.Method = HttpMethods.Get;
            request.Path = query < 0 ? address : address[..query];
            request.QueryString = query < 0 ? QueryString.Empty : new QueryString(address[query..]);
            request.ContentType = null;
            request.ContentLength = null;
            context.Response.StatusCode = StatusCodes.Status200OK;
            if (error is not null) context.Response.Headers[ErrorHeader] = Uri.EscapeDataString(error);
            await next(context);
        }
        finally
        {
            context.Response.Body = output;
            await transaction.RollbackAsync(CancellationToken.None);
        }
    }

    // Les enregistrements sans nom d'action sont listés : ailleurs (commandes, paiements…) ils ne s'annulent pas.
    private static readonly string[] DefaultSavePages =
        ["/Admin/Annonce", "/Admin/Boutique", "/Admin/Miels/Edit", "/Admin/Miels/Nouveau", "/Admin/OuNousTrouver", "/Admin/Reglages", "/Admin/Textes/Edit", "/Admin/Textes/Logo"];

    private static bool IsSave(HttpRequest request)
    {
        if (!request.Path.StartsWithSegments("/Admin")) return false;
        var handler = request.Query["handler"].ToString();
        if (handler.Length == 0) return DefaultSavePages.Any(page => request.Path.StartsWithSegments(page));
        return handler.StartsWith("Save", StringComparison.OrdinalIgnoreCase)
            || handler.StartsWith("Add", StringComparison.OrdinalIgnoreCase)
            || handler.Equals("Fonts", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPublicPage(string url) =>
        url.StartsWith('/') && !url.StartsWith("//") && !url.Contains('\\')
        && !url.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase);
}
