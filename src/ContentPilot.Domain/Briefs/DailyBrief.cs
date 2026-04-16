using System.Text.Json;
using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Briefs;

public sealed class DailyBrief : Entity
{
    private DailyBrief() { }

    public DailyBrief(string userId, DateOnly briefDate, Verdict verdict, JsonDocument payload, string modelUsed)
    {
        UserId = userId;
        BriefDate = briefDate;
        Verdict = verdict;
        Payload = payload;
        ModelUsed = modelUsed;
        Feedback = BriefFeedback.None;
    }

    public string UserId { get; private set; } = default!;
    public DateOnly BriefDate { get; private set; }
    public Verdict Verdict { get; private set; }
    public JsonDocument Payload { get; private set; } = default!;
    public string ModelUsed { get; private set; } = "";
    public BriefFeedback Feedback { get; private set; }
    public string? FeedbackNote { get; private set; }
    public DateTimeOffset? ActedAt { get; private set; }

    public void Replace(Verdict verdict, JsonDocument payload, string modelUsed)
    {
        Payload?.Dispose();
        Verdict = verdict;
        Payload = payload;
        ModelUsed = modelUsed;
    }

    public void Record(BriefFeedback feedback, string? note, DateTimeOffset at)
    {
        Feedback = feedback;
        FeedbackNote = note;
        ActedAt = at;
    }
}
