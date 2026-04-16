using System.Net;
using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.Logging;
using Refit;

namespace ContentPilot.Infrastructure.Social.Instagram;

internal sealed class InstagramAdapter(
    IInstagramGraphApi api,
    InstagramOAuth oauth,
    ITokenProtector tokens,
    ILogger<InstagramAdapter> log) : ISocialPlatformAdapter
{
    public Platform Platform => Platform.Instagram;

    public async Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct)
    {
        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        var fields = "id,username,name,profile_picture_url,account_type,followers_count,follows_count,media_count";
        try
        {
            var me = await api.GetMeAsync(fields, token, ct);
            return new AccountProfileSnapshot(me.Id, me.Username ?? account.Handle, me.Name, me.ProfilePictureUrl);
        }
        catch (ApiException ex) when (IsAuthFailure(ex))
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram auth expired", ex);
        }
        catch (ApiException ex)
        {
            throw Wrap(ex);
        }
    }

    public async Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct)
    {
        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        try
        {
            var me = await api.GetMeAsync("id,followers_count,media_count", token, ct);

            var period = window switch
            {
                MetricsWindow.Last7Days => "day",
                MetricsWindow.Last30Days => "days_28",
                _ => "days_28"
            };

            var insights = await api.GetUserInsightsAsync(
                userId: me.Id,
                metric: "reach,impressions,profile_views",
                period: period,
                metricType: "total_value",
                accessToken: token,
                ct: ct);

            long reach = SumValue(insights, "reach");
            long impressions = SumValue(insights, "impressions");
            long followers = me.FollowersCount ?? 0;
            double engagement = followers > 0 ? (double)reach / followers : 0;

            var raw = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                me,
                insights = insights.Data,
                window = window.ToString()
            }));

            return new AccountMetricsSnapshotDto(window, followers, reach, impressions, engagement, raw);
        }
        catch (ApiException ex) when (IsAuthFailure(ex))
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram auth expired", ex);
        }
        catch (ApiException ex) when (IsScopeIssue(ex))
        {
            log.LogWarning("Instagram insights unavailable (scope/approval): {Body}", Snippet(ex.Content));
            throw new PlatformAdapterException(Platform, "Instagram insights endpoint not approved for this token.", scopeOrApprovalIssue: true, ex);
        }
        catch (ApiException ex)
        {
            throw Wrap(ex);
        }
    }

    public async Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct)
    {
        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        const string fields = "id,caption,media_type,media_product_type,media_url,permalink,thumbnail_url,timestamp,like_count,comments_count";
        try
        {
            var me = await api.GetMeAsync("id", token, ct);
            var page = await api.GetUserMediaAsync(me.Id, fields, Math.Clamp(limit, 1, 50), token, ct);
            return page.Data.Select(MapMedia).ToList();
        }
        catch (ApiException ex) when (IsAuthFailure(ex))
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram auth expired", ex);
        }
        catch (ApiException ex)
        {
            throw Wrap(ex);
        }
    }

    public async Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct)
    {
        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        try
        {
            var insights = await api.GetMediaInsightsAsync(platformPostId, "reach,impressions,likes,comments,shares,saved", token, ct);
            long reach = SumValue(insights, "reach");
            long impressions = SumValue(insights, "impressions");
            long likes = SumValue(insights, "likes");
            long comments = SumValue(insights, "comments");
            long shares = SumValue(insights, "shares");
            long saved = SumValue(insights, "saved");
            var raw = JsonDocument.Parse(JsonSerializer.Serialize(insights.Data));
            return new RemotePostInsights(platformPostId, reach, impressions, likes, comments, shares, saved, raw);
        }
        catch (ApiException ex) when (IsAuthFailure(ex))
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram auth expired", ex);
        }
        catch (ApiException ex) when (IsScopeIssue(ex))
        {
            throw new PlatformAdapterException(Platform, "Media insights not approved for this token.", true, ex);
        }
        catch (ApiException ex)
        {
            throw Wrap(ex);
        }
    }

    public Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct)
    {
        log.LogDebug("Instagram public scraping requires Business Discovery (own IG Business account). Skipping competitor scan for {Handle}.", handle);
        return Task.FromResult<IReadOnlyList<RemotePost>>(Array.Empty<RemotePost>());
    }

    public Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct)
    {
        throw new PlatformAdapterException(Platform,
            "Instagram does not support native scheduling via the Graph API; ContentPilot schedules locally and publishes at the target time.");
    }

    public async Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct)
    {
        if (post.MediaUrls.Count == 0)
            throw new PlatformAdapterException(Platform, "Instagram publish requires at least one media URL.");

        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        var caption = post.Caption + (post.Hashtags.Count > 0 ? "\n\n" + string.Join(' ', post.Hashtags.Select(h => "#" + h.TrimStart('#'))) : "");
        try
        {
            var me = await api.GetMeAsync("id", token, ct);
            var form = new Dictionary<string, string>
            {
                ["caption"] = caption,
                ["access_token"] = token
            };

            if (post.Format == Format.Reel)
            {
                form["media_type"] = "REELS";
                form["video_url"] = post.MediaUrls[0];
            }
            else
            {
                form["image_url"] = post.MediaUrls[0];
            }

            var container = await api.CreateMediaContainerAsync(me.Id, form, ct);
            var published = await api.PublishMediaAsync(me.Id, container.Id, token, ct);
            return new PublishPostResult(published.Id, DateTimeOffset.UtcNow, $"https://www.instagram.com/p/{published.Id}/");
        }
        catch (ApiException ex) when (IsAuthFailure(ex))
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram auth expired", ex);
        }
        catch (ApiException ex) when (IsScopeIssue(ex))
        {
            throw new PlatformAdapterException(Platform, "Publishing scope not approved for this token.", true, ex);
        }
        catch (ApiException ex)
        {
            throw Wrap(ex);
        }
    }

    public async Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct)
    {
        var token = tokens.Decrypt(account.Token.AccessTokenCipher, account.Token.KeyId);
        try
        {
            var refreshed = await oauth.RefreshLongLivedAsync(token, ct);
            var enc = tokens.Encrypt(refreshed.AccessToken);
            return new OAuthToken(
                AccessTokenCipher: enc,
                RefreshTokenCipher: null,
                ExpiresAt: DateTimeOffset.UtcNow.AddSeconds(refreshed.ExpiresIn),
                KeyId: tokens.ActiveKeyId,
                Scopes: account.Token.Scopes);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new PlatformAuthExpiredException(Platform, "Instagram refresh failed; reauth required.", ex);
        }
    }

    private static RemotePost MapMedia(InstagramMediaDto m)
    {
        var format = MapFormat(m.MediaType, m.MediaProductType);
        var metrics = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            likes = m.LikeCount,
            comments = m.CommentsCount
        }));
        return new RemotePost(
            PlatformPostId: m.Id,
            Format: format,
            PublishedAt: m.Timestamp,
            ContentText: m.Caption ?? "",
            PermalinkUrl: m.Permalink,
            MediaUrl: m.MediaUrl ?? m.ThumbnailUrl,
            RawMetrics: metrics);
    }

    private static Format MapFormat(string? mediaType, string? productType) => (mediaType, productType) switch
    {
        ("VIDEO", "REELS") => Format.Reel,
        ("VIDEO", _) => Format.LongVideo,
        ("CAROUSEL_ALBUM", _) => Format.Carousel,
        _ => Format.Image
    };

    private static long SumValue(InstagramInsightsEnvelope env, string name)
    {
        var item = env.Data.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
        if (item is null) return 0;
        long total = 0;
        foreach (var v in item.Values)
        {
            if (v.Value.ValueKind == JsonValueKind.Number && v.Value.TryGetInt64(out var n)) total += n;
        }
        return total;
    }

    private static bool IsAuthFailure(ApiException ex) =>
        ex.StatusCode is HttpStatusCode.Unauthorized
        || (ex.StatusCode == HttpStatusCode.BadRequest && ex.Content?.Contains("OAuthException", StringComparison.OrdinalIgnoreCase) == true);

    private static bool IsScopeIssue(ApiException ex) =>
        ex.StatusCode == HttpStatusCode.Forbidden
        || (ex.Content?.Contains("permission", StringComparison.OrdinalIgnoreCase) ?? false)
        || (ex.Content?.Contains("scope", StringComparison.OrdinalIgnoreCase) ?? false);

    private PlatformAdapterException Wrap(ApiException ex)
    {
        if (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retryAfter = ex.Headers?.RetryAfter?.Delta;
            return new PlatformRateLimitException(Platform, retryAfter, ex);
        }
        return new PlatformAdapterException(Platform, $"Instagram API error ({(int?)ex.StatusCode}): {Snippet(ex.Content)}", false, ex);
    }

    private static string Snippet(string? body) =>
        string.IsNullOrEmpty(body) ? "" : (body.Length > 240 ? body[..240] + "..." : body);
}
