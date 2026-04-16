using System.Text.Json;
using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Content;

public sealed class Post : Entity
{
    private Post() { }

    public Post(Guid socialAccountId, string platformPostId, Format format, DateTimeOffset publishedAt, string contentText)
    {
        SocialAccountId = socialAccountId;
        PlatformPostId = platformPostId;
        Format = format;
        PublishedAt = publishedAt;
        ContentText = contentText;
        Metrics = JsonDocument.Parse("{}");
    }

    public Guid SocialAccountId { get; private set; }
    public string PlatformPostId { get; private set; } = default!;
    public Format Format { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }
    public string ContentText { get; private set; } = "";
    public string? PermalinkUrl { get; private set; }
    public string? MediaUrl { get; private set; }
    public JsonDocument Metrics { get; private set; } = default!;
    public DateTimeOffset MetricsCapturedAt { get; private set; }

    public void UpdateMetrics(JsonDocument metrics, DateTimeOffset capturedAt)
    {
        Metrics?.Dispose();
        Metrics = metrics;
        MetricsCapturedAt = capturedAt;
    }

    public void SetPermalink(string? url) => PermalinkUrl = url;
    public void SetMedia(string? url) => MediaUrl = url;
}
