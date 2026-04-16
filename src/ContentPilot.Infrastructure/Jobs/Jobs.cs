using ContentPilot.Application.Briefs;
using ContentPilot.Application.Social;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Infrastructure.Jobs;

public static class JobNames
{
    public const string SyncAccountMetrics = "sync-account-metrics";
    public const string ScanCompetitors = "scan-competitors";
    public const string GenerateDailyBrief = "generate-daily-brief";
    public const string RefreshOAuthTokens = "refresh-oauth-tokens";
    public const string PublishScheduledPost = "publish-scheduled-post";
}

public sealed class SyncAccountMetricsJob(SyncAccountMetricsHandler handler, ILogger<SyncAccountMetricsJob> log)
{
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public Task RunAsync(Guid socialAccountId, string correlationId, CancellationToken ct)
    {
        using var _ = log.BeginScope(new Dictionary<string, object?>
        {
            ["job"] = JobNames.SyncAccountMetrics,
            ["socialAccountId"] = socialAccountId,
            ["correlationId"] = correlationId
        });
        return handler.HandleAsync(socialAccountId, ct);
    }
}

public sealed class ScanCompetitorsJob(ScanCompetitorsHandler handler, ILogger<ScanCompetitorsJob> log)
{
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public Task RunAsync(string userId, string correlationId, CancellationToken ct)
    {
        using var _ = log.BeginScope(new Dictionary<string, object?>
        {
            ["job"] = JobNames.ScanCompetitors,
            ["userId"] = userId,
            ["correlationId"] = correlationId
        });
        return handler.HandleAsync(userId, ct);
    }
}

public sealed class GenerateDailyBriefJob(GenerateDailyBriefHandler handler, ILogger<GenerateDailyBriefJob> log)
{
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = new[] { 60, 300, 900 })]
    public async Task RunAsync(string userId, string correlationId, CancellationToken ct)
    {
        using var _ = log.BeginScope(new Dictionary<string, object?>
        {
            ["job"] = JobNames.GenerateDailyBrief,
            ["userId"] = userId,
            ["correlationId"] = correlationId
        });
        await handler.HandleAsync(userId, ct);
    }
}

public sealed class RefreshOAuthTokensJob(RefreshOAuthTokensHandler handler, ILogger<RefreshOAuthTokensJob> log)
{
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public Task RunAsync(string correlationId, CancellationToken ct)
    {
        using var _ = log.BeginScope(new Dictionary<string, object?>
        {
            ["job"] = JobNames.RefreshOAuthTokens,
            ["correlationId"] = correlationId
        });
        return handler.HandleAsync(ct);
    }
}

public sealed class PublishScheduledPostJob(PublishScheduledPostHandler handler, ILogger<PublishScheduledPostJob> log)
{
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = new[] { 30, 120, 600 })]
    public Task RunAsync(Guid scheduledPostId, string correlationId, CancellationToken ct)
    {
        using var _ = log.BeginScope(new Dictionary<string, object?>
        {
            ["job"] = JobNames.PublishScheduledPost,
            ["scheduledPostId"] = scheduledPostId,
            ["correlationId"] = correlationId
        });
        return handler.HandleAsync(scheduledPostId, ct);
    }
}
