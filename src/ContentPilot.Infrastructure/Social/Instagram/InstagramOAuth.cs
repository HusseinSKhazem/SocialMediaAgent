using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Social.Instagram;

public sealed class InstagramOAuth(HttpClient http, IOptions<InstagramOptions> opts)
{
    private readonly InstagramOptions _opts = opts.Value;

    public string BuildAuthorizeUrl(string state)
    {
        var qs = new Dictionary<string, string?>
        {
            ["client_id"] = _opts.AppId,
            ["redirect_uri"] = _opts.RedirectUri,
            ["scope"] = _opts.Scopes,
            ["response_type"] = "code",
            ["state"] = state
        };
        var enc = string.Join("&", qs.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
        return $"{_opts.AuthBaseUrl.TrimEnd('/')}/oauth/authorize?{enc}";
    }

    public async Task<InstagramTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = _opts.AppId,
            ["client_secret"] = _opts.AppSecret,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = _opts.RedirectUri,
            ["code"] = code
        });
        using var resp = await http.PostAsync($"{_opts.GraphBaseUrl.TrimEnd('/')}/oauth/access_token", form, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<InstagramTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response");
    }

    public async Task<InstagramLongLivedTokenResponse> ExchangeToLongLivedAsync(string shortLivedToken, CancellationToken ct)
    {
        var url = $"{_opts.GraphBaseUrl.TrimEnd('/')}/access_token?grant_type=ig_exchange_token&client_secret={Uri.EscapeDataString(_opts.AppSecret)}&access_token={Uri.EscapeDataString(shortLivedToken)}";
        using var resp = await http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<InstagramLongLivedTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty long-lived token response");
    }

    public async Task<InstagramLongLivedTokenResponse> RefreshLongLivedAsync(string accessToken, CancellationToken ct)
    {
        var url = $"{_opts.GraphBaseUrl.TrimEnd('/')}/refresh_access_token?grant_type=ig_refresh_token&access_token={Uri.EscapeDataString(accessToken)}";
        using var resp = await http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<InstagramLongLivedTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty refresh response");
    }
}

public sealed record InstagramTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("user_id")] long UserId,
    [property: JsonPropertyName("permissions")] string? Permissions);

public sealed record InstagramLongLivedTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] long ExpiresIn);
