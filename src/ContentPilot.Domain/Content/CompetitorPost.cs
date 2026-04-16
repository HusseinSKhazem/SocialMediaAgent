using System.Text.Json;
using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Content;

public sealed class CompetitorPost : Entity
{
    private CompetitorPost() { }

    public CompetitorPost(Guid competitorId, string platformPostId, Format format, DateTimeOffset publishedAt, string contentText)
    {
        CompetitorId = competitorId;
        PlatformPostId = platformPostId;
        Format = format;
        PublishedAt = publishedAt;
        ContentText = contentText;
        Metrics = JsonDocument.Parse("{}");
        MediaUrls = JsonDocument.Parse("[]");
    }

    public Guid CompetitorId { get; private set; }
    public string PlatformPostId { get; private set; } = default!;
    public Format Format { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }
    public string ContentText { get; private set; } = "";
    public string? PermalinkUrl { get; private set; }
    public JsonDocument MediaUrls { get; private set; } = default!;
    public JsonDocument Metrics { get; private set; } = default!;
    public DateTimeOffset MetricsCapturedAt { get; private set; }
    public double EngagementVelocity { get; private set; }

    public void Update(JsonDocument metrics, JsonDocument mediaUrls, double engagementVelocity, string? permalink, DateTimeOffset capturedAt)
    {
        Metrics?.Dispose();
        MediaUrls?.Dispose();
        Metrics = metrics;
        MediaUrls = mediaUrls;
        EngagementVelocity = engagementVelocity;
        PermalinkUrl = permalink;
        MetricsCapturedAt = capturedAt;
    }
}
