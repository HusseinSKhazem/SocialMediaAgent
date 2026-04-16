using ContentPilot.Domain.Social;

namespace ContentPilot.Application.Abstractions;

public class PlatformAdapterException : Exception
{
    public Platform Platform { get; }
    public bool ScopeOrApprovalIssue { get; }

    public PlatformAdapterException(Platform platform, string message, bool scopeOrApprovalIssue = false, Exception? inner = null)
        : base(message, inner)
    {
        Platform = platform;
        ScopeOrApprovalIssue = scopeOrApprovalIssue;
    }
}

public sealed class PlatformAuthExpiredException(Platform platform, string message, Exception? inner = null)
    : PlatformAdapterException(platform, message, false, inner);

public sealed class PlatformRateLimitException(Platform platform, TimeSpan? retryAfter, Exception? inner = null)
    : PlatformAdapterException(platform, "Rate limit hit", false, inner)
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
