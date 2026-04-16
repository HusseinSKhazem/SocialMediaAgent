using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Social.YouTube;

public sealed class YouTubeOptions
{
    public const string SectionName = "Social:YouTube";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scopes { get; set; } = "https://www.googleapis.com/auth/youtube.readonly https://www.googleapis.com/auth/yt-analytics.readonly https://www.googleapis.com/auth/youtube.upload";
    public string AuthBaseUrl { get; set; } = "https://accounts.google.com";
    public string TokenUrl { get; set; } = "https://oauth2.googleapis.com/token";
    public string ApiBaseUrl { get; set; } = "https://www.googleapis.com";
}

public sealed class YouTubeOAuth(HttpClient http, IOptions<YouTubeOptions> opts)
{
    private readonly YouTubeOptions _opts = opts.Value;

    public string BuildAuthorizeUrl(string state)
    {
        var qs = new Dictionary<string, string?>
        {
            ["client_id"] = _opts.ClientId,
            ["redirect_uri"] = _opts.RedirectUri,
            ["response_type"] = "code",
            ["scope"] = _opts.Scopes,
            ["access_type"] = "offline",
            ["prompt"] = "consent",
            ["state"] = state
        };
        var enc = string.Join("&", qs.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
        return $"{_opts.AuthBaseUrl.TrimEnd('/')}/o/oauth2/v2/auth?{enc}";
    }

    public async Task<YouTubeTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = _opts.ClientId,
            ["client_secret"] = _opts.ClientSecret,
            ["code"] = code,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = _opts.RedirectUri
        });
        using var resp = await http.PostAsync(_opts.TokenUrl, form, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<YouTubeTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response");
    }
}

public sealed record YouTubeTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] long ExpiresIn,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string Scope,
    [property: JsonPropertyName("token_type")] string TokenType);

internal sealed class YouTubeAdapter(ILogger<YouTubeAdapter> log) : ISocialPlatformAdapter
{
    public Platform Platform => Platform.YouTube;

    public Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube channels.list scaffold: OAuth wired, channel fetch not yet implemented in this build.");

    public Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube Analytics API requires yt-analytics.readonly scope and channel ownership.", scopeOrApprovalIssue: true);

    public Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct)
    {
        log.LogDebug("YouTube playlistItems fetch not yet implemented in this scaffold.");
        return Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());
    }

    public Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube videos.list+statistics requires per-video query; pending implementation.");

    public Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());

    public Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube native scheduling exposed via videos.insert with publishAt; not implemented in this scaffold.");

    public Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube videos.insert (resumable upload) not implemented in this scaffold.");

    public Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "YouTube refresh-token exchange not yet wired in this scaffold.");
}
