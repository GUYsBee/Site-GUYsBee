using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;

namespace GuysBee.Services;

public sealed class MetaCardOptions(IConfiguration configuration)
{
    public string AppId { get; } = configuration["Meta:AppId"]?.Trim() ?? "";
    public string AppSecret { get; } = configuration["Meta:AppSecret"]?.Trim() ?? "";
    public string LoginConfigId { get; } = configuration["Meta:LoginConfigId"]?.Trim() ?? "";
    public string PageId { get; } = configuration["Meta:PageId"]?.Trim() ?? "";
    public Uri? Origin { get; } = ReadOrigin(configuration["Meta:PublicOrigin"]);
    public bool Configured => IsId(AppId) && AppSecret.Length > 0 && IsId(LoginConfigId) && IsId(PageId) && Origin is not null;
    public string CallbackUrl => new Uri(Origin!, "/Admin/Carte/Reseaux?handler=Rappel").AbsoluteUri;
    public bool AvailableOn(HostString host) => Configured
        && string.Equals(Origin!.IdnHost, host.Host, StringComparison.OrdinalIgnoreCase) && Origin.Port == (host.Port ?? 443);

    internal static bool IsId(string? id) => id is { Length: > 0 and <= 32 } && id.All(char.IsAsciiDigit);

    private static Uri? ReadOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
        && url.HostNameType == UriHostNameType.Dns && url.Host.Contains('.') && !url.IsLoopback
        && url.UserInfo.Length == 0 && url.PathAndQuery == "/" && url.Fragment.Length == 0 ? url : null;
}

public sealed record MetaCardTarget(string Id, string Name);
public sealed record MetaCardTargets(MetaCardTarget Facebook, MetaCardTarget? Instagram);
public sealed record MetaCardConnection(string AppId, MetaCardTargets Targets, string PageToken);
public sealed record MetaCardPost(string Id, bool CaptionMissing = false);

public sealed class MetaCardException(int? code = null) : Exception("Meta did not confirm the operation.")
{
    public int? Code { get; } = code;
}

public sealed class MetaCardPublishing(HttpClient http, MetaCardOptions options, ILogger<MetaCardPublishing> logger)
{
    public const string Version = "v27.0";

    public string LoginUrl(string state) => QueryHelpers.AddQueryString($"https://www.facebook.com/{Version}/dialog/oauth",
        new Dictionary<string, string?>
        {
            ["client_id"] = options.AppId, ["config_id"] = options.LoginConfigId, ["redirect_uri"] = options.CallbackUrl,
            ["response_type"] = "code", ["override_default_response_type"] = "true", ["state"] = state
        });

    public async Task<MetaCardConnection?> ConnectAsync(string code, CancellationToken ct)
    {
        var tokenPath = QueryHelpers.AddQueryString("oauth/access_token", new Dictionary<string, string?>
        {
            ["client_id"] = options.AppId, ["client_secret"] = options.AppSecret,
            ["redirect_uri"] = options.CallbackUrl, ["code"] = code
        });
        var shortLived = await GetTokenAsync(tokenPath, ct);
        var longLived = await GetTokenAsync(QueryHelpers.AddQueryString("oauth/access_token", new Dictionary<string, string?>
        {
            ["client_id"] = options.AppId, ["client_secret"] = options.AppSecret,
            ["grant_type"] = "fb_exchange_token", ["fb_exchange_token"] = shortLived
        }), ct);

        var accounts = new Dictionary<string, string?>
        {
            ["fields"] = "id,name,tasks,access_token,instagram_business_account{id,username}", ["limit"] = "100"
        };
        for (var i = 0; i < 10; i++)
        {
            var result = await SendAsync<Accounts>("me/accounts", longLived, HttpMethod.Get, accounts, ct);
            var page = result.Data?.FirstOrDefault(p => p.Id == options.PageId);
            if (page is not null)
            {
                if (string.IsNullOrWhiteSpace(page.AccessToken) || string.IsNullOrWhiteSpace(page.Name)
                    || page.Tasks?.Any(t => t is "CREATE_CONTENT" or "PROFILE_PLUS_CREATE_CONTENT") != true)
                    return null;

                var fb = new MetaCardTarget(options.PageId, page.Name);
                var ig = page.Instagram is { Id: { } id, Username: { Length: > 0 } username } && MetaCardOptions.IsId(id)
                    ? new MetaCardTarget(id, "@" + username) : null;
                return new(options.AppId, new(fb, ig), page.AccessToken);
            }
            if (result.Paging is not { Next.Length: > 0, Cursors.After.Length: > 0 } paging)
                return null;
            accounts["after"] = paging.Cursors!.After;
        }
        return null;
    }

    public async Task<MetaCardPost> PublishAsync(MetaCardConnection connection, MetaCardTarget target, bool instagram,
        string imageUrl, string caption, string alt, CancellationToken ct)
    {
        var token = connection.PageToken;
        if (!instagram)
        {
            var photo = await PostAsync<Published>($"{target.Id}/photos", token, new()
            {
                ["url"] = imageUrl, ["published"] = "true", ["caption"] = caption, ["alt_text_custom"] = alt
            }, ct);
            return new(Require(photo.PostId ?? photo.Id));
        }

        var container = await PostAsync<Published>($"{target.Id}/media", token, new()
        {
            ["image_url"] = imageUrl, ["caption"] = caption, ["alt_text"] = alt
        }, ct);
        var containerId = Require(container.Id);
        if (!MetaCardOptions.IsId(containerId)) throw new MetaCardException();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var status = await SendAsync<ContainerStatus>(containerId, token, HttpMethod.Get, new()
            {
                ["fields"] = "status_code"
            }, ct);
            if (status.Code == "FINISHED")
            {
                var media = await PostAsync<Published>($"{target.Id}/media_publish", token, new()
                {
                    ["creation_id"] = containerId
                }, ct);
                return new(Require(media.Id), media.ConfigIssue == "CAPTION_NOT_ATTACHED");
            }
            if (status.Code != "IN_PROGRESS") break;
            if (attempt < 4) await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
        throw new MetaCardException();
    }

    private async Task<string> GetTokenAsync(string path, CancellationToken ct) =>
        Require((await SendAsync<Access>(path, null, HttpMethod.Get, new(), ct)).Token);

    private Task<T> PostAsync<T>(string path, string token, Dictionary<string, string?> fields, CancellationToken ct) =>
        SendAsync<T>(path, token, HttpMethod.Post, fields, ct);

    private async Task<T> SendAsync<T>(string path, string? token, HttpMethod method,
        Dictionary<string, string?> fields, CancellationToken ct)
    {
        var parameters = new Dictionary<string, string?>(fields);
        if (token is not null)
        {
            parameters["appsecret_proof"] = Convert.ToHexStringLower(HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(options.AppSecret), Encoding.UTF8.GetBytes(token)));
        }

        using var request = new HttpRequestMessage(method, method == HttpMethod.Get && parameters.Count > 0
            ? QueryHelpers.AddQueryString(path, parameters) : path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (method == HttpMethod.Post) request.Content = new FormUrlEncodedContent(parameters);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new MetaCardException();

            var error = await response.Content.ReadFromJsonAsync<Failure>(ct);
            logger.LogWarning("Meta Graph refused an operation: HTTP {Status}, code {Code}.",
                (int)response.StatusCode, error?.Error?.Code);
            throw new MetaCardException(error?.Error?.Code);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is OperationCanceledException && !ct.IsCancellationRequested)
        {
            // Les URL de l'échange OAuth contiennent le secret de l'application.
            logger.LogWarning("Meta Graph did not return a usable response ({ErrorType}).", e.GetType().Name);
            throw new MetaCardException();
        }
    }

    private static string Require(string? value) => !string.IsNullOrWhiteSpace(value) ? value : throw new MetaCardException();

    private sealed record Access([property: JsonPropertyName("access_token")] string? Token);
    private sealed record Accounts(Account[]? Data, Paging? Paging);
    private sealed record Account(string? Id, string? Name, string[]? Tasks,
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("instagram_business_account")] InstagramAccount? Instagram);
    private sealed record InstagramAccount(string? Id, string? Username);
    private sealed record Paging(string? Next, Cursors? Cursors);
    private sealed record Cursors(string? After);
    private sealed record Published(string? Id, [property: JsonPropertyName("post_id")] string? PostId,
        [property: JsonPropertyName("config_issue")] string? ConfigIssue);
    private sealed record ContainerStatus([property: JsonPropertyName("status_code")] string? Code);
    private sealed record Failure(GraphError? Error);
    private sealed record GraphError(int? Code);
}
