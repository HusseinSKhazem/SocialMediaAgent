using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Social;

public sealed class SocialAccount : Entity
{
    private SocialAccount() { }

    public SocialAccount(string userId, Platform platform, string platformUserId, string handle, OAuthToken token)
    {
        UserId = userId;
        Platform = platform;
        PlatformUserId = platformUserId;
        Handle = handle;
        Token = token;
        Status = AccountStatus.Active;
    }

    public string UserId { get; private set; } = default!;
    public Platform Platform { get; private set; }
    public string PlatformUserId { get; private set; } = default!;
    public string Handle { get; private set; } = default!;
    public string? DisplayName { get; private set; }
    public string? AvatarUrl { get; private set; }
    public OAuthToken Token { get; private set; } = default!;
    public AccountStatus Status { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? LastSyncAt { get; private set; }

    public void UpdateProfile(string handle, string? displayName, string? avatarUrl)
    {
        Handle = handle;
        DisplayName = displayName;
        AvatarUrl = avatarUrl;
    }

    public void RefreshToken(OAuthToken token)
    {
        Token = token;
        Status = AccountStatus.Active;
        LastError = null;
    }

    public void MarkSynced(DateTimeOffset at)
    {
        LastSyncAt = at;
        if (Status == AccountStatus.Error) Status = AccountStatus.Active;
        LastError = null;
    }

    public void MarkError(string reason)
    {
        Status = AccountStatus.Error;
        LastError = reason;
    }

    public void MarkNeedsReauth(string? reason = null)
    {
        Status = AccountStatus.NeedsReauth;
        LastError = reason;
    }

    public void Disconnect()
    {
        Status = AccountStatus.Disconnected;
    }
}
