using ContentPilot.Domain.Social;
using FluentAssertions;

namespace ContentPilot.Tests.Domain;

public sealed class SocialAccountTests
{
    private static SocialAccount NewAccount() =>
        new(
            userId: "user-1",
            platform: Platform.Instagram,
            platformUserId: "ig-123",
            handle: "tester",
            token: new OAuthToken("c", null, DateTimeOffset.UtcNow.AddDays(30), "k1", "scope"));

    [Fact]
    public void MarkError_sets_error_status_and_message()
    {
        var a = NewAccount();
        a.MarkError("boom");

        a.Status.Should().Be(AccountStatus.Error);
        a.LastError.Should().Be("boom");
    }

    [Fact]
    public void MarkSynced_clears_error_state()
    {
        var a = NewAccount();
        a.MarkError("boom");
        a.MarkSynced(DateTimeOffset.UtcNow);

        a.Status.Should().Be(AccountStatus.Active);
        a.LastError.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_restores_active_state_after_NeedsReauth()
    {
        var a = NewAccount();
        a.MarkNeedsReauth("expired");
        var newToken = new OAuthToken("c2", null, DateTimeOffset.UtcNow.AddDays(60), "k1", "scope");
        a.RefreshToken(newToken);

        a.Status.Should().Be(AccountStatus.Active);
        a.Token.AccessTokenCipher.Should().Be("c2");
        a.LastError.Should().BeNull();
    }
}
