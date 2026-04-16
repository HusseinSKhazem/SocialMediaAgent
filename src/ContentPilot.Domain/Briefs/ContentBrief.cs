using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;

namespace ContentPilot.Domain.Briefs;

public sealed record ContentBrief(
    Platform Platform,
    Format Format,
    string Hook,
    string Caption,
    IReadOnlyList<string> Hashtags,
    DateTimeOffset SuggestedPostAtUtc,
    string ThumbnailDirection,
    string Reasoning);
