using ContentPilot.Domain.Social;

namespace ContentPilot.Domain.Briefs;

public sealed record CompetitorSignal(
    Platform Platform,
    string Handle,
    string Summary,
    string WhyItWorks,
    string? PermalinkUrl);
