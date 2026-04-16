using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Social.XPlatform;

public sealed class XOptions
{
    public const string SectionName = "Social:X";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scopes { get; set; } = "tweet.read tweet.write users.read offline.access";
    public string AuthBaseUrl { get; set; } = "https://twitter.com";
    public string ApiBaseUrl { get; set; } = "https://api.twitter.com";
}

public sealed class XOAuth(HttpClient http, IOptions<XOptions> opts)
{
    private readonly XOptions _opts = opts.Value;

    public (string url, string codeVerifier) BuildAuthorizeUrl(string state)
    {
        var verifier = GenerateCodeVerifier();
        var challenge = ToCodeChallenge(verifier);
        var qs = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = _opts.ClientId,
            ["redirect_uri"] = _opts.RedirectUri,
            ["scope"] = _opts.Scopes,
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        var enc = string.Join("&", qs.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
        return ($"{_opts.AuthBaseUrl.TrimEnd('/')}/i/oauth2/authorize?{enc}", verifier);
    }

    public async Task<XTokenResponse> ExchangeCodeAsync(string code, string codeVerifier, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code,
            ["grant_type"] = "authorization_code",
            ["client_id"] = _opts.ClientId,
            ["redirect_uri"] = _opts.RedirectUri,
            ["code_verifier"] = codeVerifier
        });
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_opts.ApiBaseUrl.TrimEnd('/')}/2/oauth2/token") { Content = form };
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_opts.ClientId}:{_opts.ClientSecret}")));
        using var resp = await http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<XTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response");
    }

    private static string GenerateCodeVerifier()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string ToCodeChallenge(string verifier)
    {
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}

public sealed record XTokenResponse(
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] long ExpiresIn,
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string Scope);

internal sealed class XAdapter(ILogger<XAdapter> log) : ISocialPlatformAdapter
{
    public Platform Platform => Platform.X;

    public Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X /2/users/me wired in scaffold; production fetch pending.");

    public Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X analytics requires elevated access tier.", scopeOrApprovalIssue: true);

    public Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct)
    {
        log.LogDebug("X /2/users/:id/tweets call not implemented in this scaffold.");
        return Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());
    }

    public Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X tweet insights pending implementation.");

    public Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());

    public Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X has no native API scheduling; ContentPilot schedules locally.");

    public Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X /2/tweets POST scaffold; production publish pending.");

    public Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "X refresh-token exchange scaffold; production refresh pending.");
}
