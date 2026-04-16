using System.Text.Json;
using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Content;

public enum ScheduledPostStatus
{
    Pending = 1,
    Publishing = 2,
    Published = 3,
    Failed = 4,
    Cancelled = 5
}

public sealed class ScheduledPost : Entity
{
    private ScheduledPost() { }

    public ScheduledPost(string userId, Guid socialAccountId, DateTimeOffset scheduledFor, JsonDocument payload)
    {
        UserId = userId;
        SocialAccountId = socialAccountId;
        ScheduledFor = scheduledFor;
        Payload = payload;
        Status = ScheduledPostStatus.Pending;
    }

    public string UserId { get; private set; } = default!;
    public Guid SocialAccountId { get; private set; }
    public DateTimeOffset ScheduledFor { get; private set; }
    public ScheduledPostStatus Status { get; private set; }
    public JsonDocument Payload { get; private set; } = default!;
    public string? LastError { get; private set; }
    public string? PublishedPostId { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public int Attempts { get; private set; }

    public void MarkPublishing() => Status = ScheduledPostStatus.Publishing;

    public void MarkPublished(string platformPostId, DateTimeOffset at)
    {
        Status = ScheduledPostStatus.Published;
        PublishedPostId = platformPostId;
        PublishedAt = at;
        LastError = null;
    }

    public void MarkFailed(string reason)
    {
        Status = ScheduledPostStatus.Failed;
        LastError = reason;
        Attempts += 1;
    }

    public void Cancel() => Status = ScheduledPostStatus.Cancelled;

    public void Reschedule(DateTimeOffset when)
    {
        ScheduledFor = when;
        Status = ScheduledPostStatus.Pending;
    }
}
