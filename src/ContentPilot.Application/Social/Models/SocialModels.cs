using System.Text.Json;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;

namespace ContentPilot.Application.Social.Models;

public sealed record AccountProfileSnapshot(
    string PlatformUserId,
    string Handle,
    string? DisplayName,
    string? AvatarUrl);

public sealed record AccountMetricsSnapshotDto(
    MetricsWindow Window,
    long Followers,
    long Reach,
    long Impressions,
    double EngagementRate,
    JsonDocument Raw);

public sealed record RemotePost(
    string PlatformPostId,
    Format Format,
    DateTimeOffset PublishedAt,
    string ContentText,
    string? PermalinkUrl,
    string? MediaUrl,
    JsonDocument? RawMetrics);

public sealed record RemotePostInsights(
    string PlatformPostId,
    long Reach,
    long Impressions,
    long Likes,
    long Comments,
    long Shares,
    long Saves,
    JsonDocument Raw);

public sealed record OutgoingPost(
    Platform Platform,
    Format Format,
    string Caption,
    IReadOnlyList<string> Hashtags,
    IReadOnlyList<string> MediaUrls,
    string? FirstComment);

public sealed record SchedulePostResult(string ProviderJobId, DateTimeOffset ScheduledAtUtc);

public sealed record PublishPostResult(string PlatformPostId, DateTimeOffset PublishedAtUtc, string? PermalinkUrl);
