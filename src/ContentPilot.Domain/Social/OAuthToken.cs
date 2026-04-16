namespace ContentPilot.Domain.Social;

public sealed record OAuthToken(
    string AccessTokenCipher,
    string? RefreshTokenCipher,
    DateTimeOffset? ExpiresAt,
    string KeyId,
    string Scopes)
{
    public bool IsExpired(DateTimeOffset now) =>
        ExpiresAt.HasValue && ExpiresAt.Value <= now;

    public bool ExpiresWithin(TimeSpan window, DateTimeOffset now) =>
        ExpiresAt.HasValue && ExpiresAt.Value - now <= window;
}
