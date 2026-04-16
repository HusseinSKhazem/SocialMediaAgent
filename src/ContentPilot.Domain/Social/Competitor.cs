using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Social;

public sealed class Competitor : Entity
{
    private Competitor() { }

    public Competitor(string userId, Platform platform, string handle, string? platformUserId, string? note)
    {
        UserId = userId;
        Platform = platform;
        Handle = handle;
        PlatformUserId = platformUserId;
        Note = note;
    }

    public string UserId { get; private set; } = default!;
    public Platform Platform { get; private set; }
    public string Handle { get; private set; } = default!;
    public string? PlatformUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset? LastScannedAt { get; private set; }

    public void Resolve(string platformUserId)
    {
        PlatformUserId = platformUserId;
    }

    public void MarkScanned(DateTimeOffset at)
    {
        LastScannedAt = at;
    }
}
