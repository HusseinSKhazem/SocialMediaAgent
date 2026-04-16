using ContentPilot.Application.Abstractions;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Infrastructure.Jobs;

public sealed class RecurringJobsRegistrar(
    IRecurringJobManager recurring,
    IBackgroundJobClient background,
    ISocialAccountRepository accounts,
    ILogger<RecurringJobsRegistrar> log)
{
    public async Task RegisterGlobalAsync(CancellationToken ct)
    {
        recurring.AddOrUpdate<RefreshOAuthTokensJob>(
            JobNames.RefreshOAuthTokens,
            j => j.RunAsync(Guid.NewGuid().ToString(), CancellationToken.None),
            Cron.Hourly());

        var allAccounts = await accounts.ListExpiringAsync(DateTimeOffset.MaxValue, ct);
        foreach (var a in allAccounts)
        {
            recurring.AddOrUpdate<SyncAccountMetricsJob>(
                $"{JobNames.SyncAccountMetrics}:{a.Id}",
                j => j.RunAsync(a.Id, Guid.NewGuid().ToString(), CancellationToken.None),
                "0 */6 * * *");
        }

        log.LogInformation("Registered {Count} recurring sync jobs and global token refresh.", allAccounts.Count);
    }

    public void RegisterPerUser(string userId, string ianaTimezone)
    {
        var tz = ResolveTz(ianaTimezone);
        recurring.AddOrUpdate<GenerateDailyBriefJob>(
            $"{JobNames.GenerateDailyBrief}:{userId}",
            j => j.RunAsync(userId, Guid.NewGuid().ToString(), CancellationToken.None),
            "0 7 * * *",
            new RecurringJobOptions { TimeZone = tz });

        recurring.AddOrUpdate<ScanCompetitorsJob>(
            $"{JobNames.ScanCompetitors}:{userId}",
            j => j.RunAsync(userId, Guid.NewGuid().ToString(), CancellationToken.None),
            "0 */12 * * *");
    }

    public string SchedulePublish(Guid scheduledPostId, DateTimeOffset whenUtc)
    {
        return background.Schedule<PublishScheduledPostJob>(
            j => j.RunAsync(scheduledPostId, Guid.NewGuid().ToString(), CancellationToken.None),
            whenUtc);
    }

    public string EnqueueSyncNow(Guid socialAccountId)
    {
        return background.Enqueue<SyncAccountMetricsJob>(
            j => j.RunAsync(socialAccountId, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    public string EnqueueBriefNow(string userId)
    {
        return background.Enqueue<GenerateDailyBriefJob>(
            j => j.RunAsync(userId, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    private static TimeZoneInfo ResolveTz(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch { return TimeZoneInfo.Utc; }
    }
}
