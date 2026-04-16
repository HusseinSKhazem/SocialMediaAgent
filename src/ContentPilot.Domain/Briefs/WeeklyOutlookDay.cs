using ContentPilot.Domain.Social;

namespace ContentPilot.Domain.Briefs;

public sealed record WeeklyOutlookDay(
    DateOnly Date,
    Verdict Verdict,
    Platform? Platform,
    string Headline);
