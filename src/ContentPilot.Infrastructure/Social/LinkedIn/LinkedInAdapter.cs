using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Social.LinkedIn;

public sealed class LinkedInOptions
{
    public const string SectionName = "Social:LinkedIn";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scopes { get; set; } = "openid profile email w_member_social r_organization_social rw_organization_admin";
    public string AuthBaseUrl { get; set; } = "https://www.linkedin.com";
    public string ApiBaseUrl { get; set; } = "https://api.linkedin.com";
}

public sealed class LinkedInOAuth(HttpClient http, IOptions<LinkedInOptions> opts)
{
    private readonly LinkedInOptions _opts = opts.Value;

    public string BuildAuthorizeUrl(string state)
    {
        var qs = new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = _opts.ClientId,
            ["redirect_uri"] = _opts.RedirectUri,
            ["scope"] = _opts.Scopes,
            ["state"] = state
        };
        var enc = string.Join("&", qs.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
        return $"{_opts.AuthBaseUrl.TrimEnd('/')}/oauth/v2/authorization?{enc}";
    }

    public async Task<LinkedInTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _opts.RedirectUri,
            ["client_id"] = _opts.ClientId,
            ["client_secret"] = _opts.ClientSecret
        });
        using var resp = await http.PostAsync($"{_opts.AuthBaseUrl.TrimEnd('/')}/oauth/v2/accessToken", form, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<LinkedInTokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response");
    }
}

public sealed record LinkedInTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] long ExpiresIn,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string? Scope);

internal sealed class LinkedInAdapter(ILogger<LinkedInAdapter> log) : ISocialPlatformAdapter
{
    public Platform Platform => Platform.LinkedIn;

    public Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn /v2/userinfo wired; full profile fetch pending in scaffold.");

    public Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn member analytics requires Marketing Developer Platform approval.", scopeOrApprovalIssue: true);

    public Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct)
    {
        log.LogDebug("LinkedIn ugcPosts/listing not implemented in this scaffold.");
        return Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());
    }

    public Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn social action stats pending implementation.");

    public Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());

    public Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn has no native API scheduling; ContentPilot schedules locally.");

    public Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn UGC post scaffold; production publish pending.");

    public Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct) =>
        throw new PlatformAdapterException(Platform, "LinkedIn refresh-token exchange scaffold.");
}
