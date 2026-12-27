using System.Security.Claims;
using System.Security.Cryptography;
using GuysBee.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static GuysBee.Services.SiteText;

namespace GuysBee.Areas.Admin.Pages.Carte;

[RequestSizeLimit(CardPublicationImages.MaxBytes + 64 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ReseauxModel(MetaCardOptions options, MetaCardPublishing meta, MetaCardConnectionStore connections,
    CardPublicationImages images, IDataProtectionProvider dataProtection, ILogger<ReseauxModel> logger) : PageModel
{
    private const string StateCookie = "__Host-GuysBee.MetaConnect";
    private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(10);
    public const int MaxCaption = 2200;
    public const int MaxAlt = 1000;

    public IActionResult OnGet() => RedirectToPage("/Carte/Index");

    public IActionResult OnPostConnecter()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!options.AvailableOn(Request.Host) || userId is null)
            return ReturnWithError(Pick("Ouvrez le back-office à l’adresse publique configurée pour connecter vos comptes.",
                "Open the admin area at the configured public address to connect your accounts."));

        var state = StateProtector(userId).Protect(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), StateLifetime);
        Response.Cookies.Append(StateCookie, state, StateCookieOptions());
        return Redirect(meta.LoginUrl(state));
    }

    public async Task<IActionResult> OnGetRappelAsync(string? state, string? code, string? error, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!options.AvailableOn(Request.Host) || userId is null || string.IsNullOrEmpty(state)
            || !string.Equals(state, Request.Cookies[StateCookie], StringComparison.Ordinal))
            return ReturnWithError(Expired());

        Response.Cookies.Delete(StateCookie, StateCookieOptions());
        try
        {
            StateProtector(userId).Unprotect(state);
        }
        catch (CryptographicException)
        {
            return ReturnWithError(Expired());
        }

        if (!string.IsNullOrEmpty(error) || string.IsNullOrWhiteSpace(code))
            return ReturnWithError(Pick("La connexion Meta n’a pas été autorisée. Aucun compte n’a été modifié.",
                "The Meta connection was not authorised. No accounts were changed."));

        try
        {
            var connection = await meta.ConnectAsync(code, ct);
            if (connection is null)
                return ReturnWithError(Pick("Meta ne donne pas accès à la Page Facebook configurée. Sélectionnez-la et vérifiez que vous pouvez y publier.",
                    "Meta did not grant access to the configured Facebook Page. Select it and make sure you can publish there."));

            await connections.SaveAsync(connection, ct);
            TempData["Message"] = connection.Targets.Instagram is null
                ? Pick("Page Facebook connectée. Associez votre compte Instagram professionnel à la Page dans Meta, puis reconnectez vos comptes.",
                    "Facebook Page connected. Link your professional Instagram account to the Page in Meta, then reconnect your accounts.")
                : Pick("Vos comptes Facebook et Instagram sont connectés.", "Your Facebook and Instagram accounts are connected.");
            return RedirectToPage("/Carte/Index");
        }
        catch (MetaCardException e)
        {
            logger.LogWarning("Meta card sign-in did not complete (Graph code {Code}).", e.Code);
            return ReturnWithError(Pick("La connexion Meta n’a pas abouti. Vérifiez les autorisations et réessayez.",
                "Could not connect to Meta. Check the permissions and try again."));
        }
    }

    public async Task<IActionResult> OnPostDeconnecterAsync(CancellationToken ct)
    {
        Response.Cookies.Delete(StateCookie, StateCookieOptions());
        await connections.RemoveAsync(ct);
        TempData["Message"] = Pick("Vos comptes ont été déconnectés de ce site.", "Your accounts have been disconnected from this site.");
        return RedirectToPage("/Carte/Index");
    }

    public async Task<IActionResult> OnPostPublierAsync(IFormFile? image, string? network, string? targetId,
        string? caption, string? alt, CancellationToken ct)
    {
        if (!options.AvailableOn(Request.Host) || await connections.ReadAsync(ct) is not { } connection)
            return PublicationError(409, Pick("Connectez d’abord vos comptes Meta.", "Connect your Meta accounts first."));

        var target = network switch
        {
            "facebook" => connection.Targets.Facebook,
            "instagram" => connection.Targets.Instagram,
            _ => null
        };
        if (target is null || !string.Equals(target.Id, targetId, StringComparison.Ordinal))
            return PublicationError(409, Pick("Le compte choisi n’est plus disponible. Rechargez la page et vérifiez la connexion.",
                "The selected account is no longer available. Reload the page and check the connection."));

        caption = caption?.Trim() ?? "";
        alt = alt?.Trim() ?? "";
        if (caption.Length > MaxCaption || alt.Length > MaxAlt)
            return PublicationError(400, Pick("Le texte de la publication est trop long.", "The post text is too long."));

        if (await CardPublicationImages.ReadJpegAsync(image, ct) is not { } jpeg)
            return PublicationError(400, Pick("L’image doit être au format carré ou portrait, en JPEG de 4 Mo maximum.",
                "Use a square or portrait JPEG of up to 4 MB."));

        var key = await images.StageAsync(jpeg, ct);
        try
        {
            var imageUrl = new Uri(options.Origin!, $"/carte-publication-image/{key}.jpg").AbsoluteUri;
            var post = await meta.PublishAsync(connection, target, network == "instagram", imageUrl, caption, alt, ct);
            var message = post.CaptionMissing
                ? Pick($"Carte publiée sur {target.Name}, mais la légende n’a pas été ajoutée.", $"Card posted to {target.Name}, but the caption was not added.")
                : Pick($"Carte publiée sur {target.Name}.", $"Card posted to {target.Name}.");
            return new JsonResult(new { message, postId = post.Id });
        }
        catch (MetaCardException e)
        {
            return PublicationError(502, e.Code is 190 or 102
                ? Pick("L’autorisation Meta a expiré. Reconnectez vos comptes.", "The Meta authorisation has expired. Reconnect your accounts.")
                : Pick("Meta n’a pas confirmé la publication. Vérifiez votre compte avant de réessayer.",
                    "Meta did not confirm the post. Check your account before trying again."));
        }
        finally
        {
            await images.RemoveAsync(key);
        }
    }

    private ITimeLimitedDataProtector StateProtector(string userId) =>
        dataProtection.CreateProtector("GuysBee.MetaConnect.v1", userId).ToTimeLimitedDataProtector();

    private static CookieOptions StateCookieOptions() => new()
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = StateLifetime, IsEssential = true
    };

    private IActionResult ReturnWithError(string message)
    {
        TempData["Error"] = message;
        return RedirectToPage("/Carte/Index");
    }

    private JsonResult PublicationError(int status, string message)
    {
        logger.LogWarning("Card publication was not confirmed (HTTP {Status}).", status);
        return new JsonResult(new { message }) { StatusCode = status };
    }

    private static string Expired() => Pick("La demande de connexion a expiré ou n’est pas valide. Relancez la connexion.",
        "The sign-in request expired or was invalid. Start the connection again.");
}
