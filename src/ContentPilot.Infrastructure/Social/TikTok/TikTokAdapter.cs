using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Social.TikTok;

public sealed class TikTokOptions
{
    public const string SectionName = "Social:TikTok";
    public string ClientKey { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scopes { get; set; } = "user.info.basic,user.info.profile,user.info.stats,video.list,video.publish";
    public string AuthBaseUrl { get; set; } = "https://www.tiktok.com";
    public string ApiBaseUrl { get; set; } = "https://open.tiktokapis.com";
}

public sealed class TikTokOAuth(HttpClient http, IOptions<TikTokOptions> opts)
{
    private readonly TikTokOptions _opts = opts.Value;

    public string BuildAuthorizeUrl(string state)
    {
        var qs = new Dictionary<string, string?>
        {
            ["client_key"] = _opts.ClientKey,
            ["scope"] = _opts.Scopes,
            ["response_type"] = "code",
            ["redirect_uri"] = _opts.RedirectUri,
            ["state"] = state
        };
        var enc = string.Join("&", qs.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
        return $"{_opts.AuthBaseUrl.TrimEnd('/')}/v2/auth/authorize?{enc}";
    }

    public async Task<TikTokTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_key"] = _opts.ClientKey,
            ["client_secret"] = _opts.ClientSecret,
            ["code"] = code,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = _opts.RedirectUri
        });
        using var resp = await http.PostAsync($"{_opts.ApiBaseUrl.TrimEnd('/')}/v2/oauth/token/", form, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<TikTokTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response");
    }
}

public sealed record TikTokTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("refresh_token")] string RefreshToken,
    [property: JsonPropertyName("expires_in")] long ExpiresIn,
    [property: JsonPropertyName("refresh_expires_in")] long RefreshExpiresIn,
    [property: JsonPropertyName("open_id")] string OpenId,
    [property: JsonPropertyName("scope")] string Scope);

internal sealed class TikTokAdapter(ILogger<TikTokAdapter> log) : ISocialPlatformAdapter
{
    public Platform Platform => Platform.TikTok;

    public Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok adapter scaffold: OAuth wired, profile fetch pending app approval (user.info.profile).", scopeOrApprovalIssue: true);

    public Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok metrics requires Display API stats (user.info.stats) app approval.", scopeOrApprovalIssue: true);

    public Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct)
    {
        log.LogDebug("TikTok video.list endpoint requires app review; returning empty.");
        return Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());
    }

    public Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok per-post insights pending app approval.", scopeOrApprovalIssue: true);

    public Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());

    public Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok scheduling not exposed via API; ContentPilot schedules locally.");

    public Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok video.publish requires Content Posting API approval.", scopeOrApprovalIssue: true);

    public Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "TikTok refresh-token call not yet wired in this scaffold.");
}
