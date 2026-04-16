using ContentPilot.Domain.Social;
using FluentAssertions;

namespace ContentPilot.Tests.Domain;

public sealed class OAuthTokenTests
{
    [Fact]
    public void IsExpired_returns_true_when_ExpiresAt_is_in_the_past()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new OAuthToken("c", null, now.AddMinutes(-1), "k1", "scope");

        token.IsExpired(now).Should().BeTrue();
    }

    [Fact]
    public void IsExpired_returns_false_when_ExpiresAt_is_null()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new OAuthToken("c", null, null, "k1", "scope");

        token.IsExpired(now).Should().BeFalse();
    }

    [Fact]
    public void ExpiresWithin_matches_sliding_window()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new OAuthToken("c", null, now.AddHours(1), "k1", "scope");

        token.ExpiresWithin(TimeSpan.FromHours(2), now).Should().BeTrue();
        token.ExpiresWithin(TimeSpan.FromMinutes(30), now).Should().BeFalse();
    }
}
