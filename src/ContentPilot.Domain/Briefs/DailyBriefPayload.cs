namespace ContentPilot.Domain.Briefs;

public sealed record DailyBriefPayload(
    Verdict Verdict,
    string VerdictReasoning,
    ContentBrief? ContentBrief,
    IReadOnlyList<CompetitorSignal> CompetitorSignals,
    IReadOnlyList<WeeklyOutlookDay> WeeklyOutlook);
