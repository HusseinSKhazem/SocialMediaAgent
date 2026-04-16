using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;

namespace ContentPilot.Application.Abstractions;

public interface ISocialPlatformAdapter
{
    Platform Platform { get; }

    Task<AccountProfileSnapshot> FetchAccountProfileAsync(SocialAccount account, CancellationToken ct);

    Task<AccountMetricsSnapshotDto> FetchAccountMetricsAsync(SocialAccount account, MetricsWindow window, CancellationToken ct);

    Task<IReadOnlyList<RemotePost>> FetchRecentPostsAsync(SocialAccount account, int limit, CancellationToken ct);

    Task<RemotePostInsights> FetchPostInsightsAsync(SocialAccount account, string platformPostId, CancellationToken ct);

    Task<IReadOnlyList<RemotePost>> FetchPublicHandleRecentPostsAsync(string handle, string? platformUserId, int limit, CancellationToken ct);

    Task<SchedulePostResult> SchedulePostAsync(SocialAccount account, OutgoingPost post, DateTimeOffset scheduledForUtc, CancellationToken ct);

    Task<PublishPostResult> PublishPostAsync(SocialAccount account, OutgoingPost post, CancellationToken ct);

    Task<OAuthToken> RefreshTokenAsync(SocialAccount account, CancellationToken ct);
}
