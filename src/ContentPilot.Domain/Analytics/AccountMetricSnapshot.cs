using System.Text.Json;
using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Analytics;

public sealed class AccountMetricSnapshot : Entity
{
    private AccountMetricSnapshot() { }

    public AccountMetricSnapshot(Guid socialAccountId, MetricsWindow window, DateTimeOffset capturedAt, JsonDocument metrics)
    {
        SocialAccountId = socialAccountId;
        Window = window;
        CapturedAt = capturedAt;
        Metrics = metrics;
    }

    public Guid SocialAccountId { get; private set; }
    public MetricsWindow Window { get; private set; }
    public DateTimeOffset CapturedAt { get; private set; }
    public JsonDocument Metrics { get; private set; } = default!;

    public long Followers { get; private set; }
    public long Reach { get; private set; }
    public long Impressions { get; private set; }
    public double EngagementRate { get; private set; }

    public void SetTopline(long followers, long reach, long impressions, double engagementRate)
    {
        Followers = followers;
        Reach = reach;
        Impressions = impressions;
        EngagementRate = engagementRate;
    }
}
