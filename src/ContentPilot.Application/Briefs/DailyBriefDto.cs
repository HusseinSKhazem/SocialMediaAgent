using System.Text.Json.Serialization;

namespace ContentPilot.Application.Briefs;

public sealed record DailyBriefDto(
    [property: JsonPropertyName("verdict")] string Verdict,
    [property: JsonPropertyName("verdict_reasoning")] string VerdictReasoning,
    [property: JsonPropertyName("content_brief")] ContentBriefDto? ContentBrief,
    [property: JsonPropertyName("competitor_signals")] IReadOnlyList<CompetitorSignalDto> CompetitorSignals,
    [property: JsonPropertyName("weekly_outlook")] IReadOnlyList<WeeklyOutlookDayDto> WeeklyOutlook);

public sealed record ContentBriefDto(
    [property: JsonPropertyName("platform")] string Platform,
    [property: JsonPropertyName("format")] string Format,
    [property: JsonPropertyName("hook")] string Hook,
    [property: JsonPropertyName("caption")] string Caption,
    [property: JsonPropertyName("hashtags")] IReadOnlyList<string> Hashtags,
    [property: JsonPropertyName("suggested_post_at_utc")] DateTimeOffset SuggestedPostAtUtc,
    [property: JsonPropertyName("thumbnail_direction")] string ThumbnailDirection,
    [property: JsonPropertyName("reasoning")] string Reasoning);

public sealed record CompetitorSignalDto(
    [property: JsonPropertyName("platform")] string Platform,
    [property: JsonPropertyName("handle")] string Handle,
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("why_it_works")] string WhyItWorks,
    [property: JsonPropertyName("permalink_url")] string? PermalinkUrl);

public sealed record WeeklyOutlookDayDto(
    [property: JsonPropertyName("date")] DateOnly Date,
    [property: JsonPropertyName("verdict")] string Verdict,
    [property: JsonPropertyName("platform")] string? Platform,
    [property: JsonPropertyName("headline")] string Headline);
