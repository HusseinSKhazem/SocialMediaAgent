using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Content;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Application.Social;

public sealed class SyncAccountMetricsHandler(
    ISocialAccountRepository accounts,
    IAccountMetricSnapshotRepository snapshots,
    IPostRepository posts,
    IPlatformAdapterFactory adapters,
    IClock clock,
    IUnitOfWork uow,
    ILogger<SyncAccountMetricsHandler> log)
{
    public async Task HandleAsync(Guid socialAccountId, CancellationToken ct)
    {
        var account = await accounts.GetAsync(socialAccountId, ct)
            ?? throw new InvalidOperationException($"SocialAccount {socialAccountId} not found");

        var adapter = adapters.For(account.Platform);
        var now = clock.UtcNow;

        try
        {
            foreach (var window in new[] { MetricsWindow.Last7Days, MetricsWindow.Last30Days })
            {
                var dto = await adapter.FetchAccountMetricsAsync(account, window, ct);
                var snap = new AccountMetricSnapshot(account.Id, dto.Window, now, dto.Raw);
                snap.SetTopline(dto.Followers, dto.Reach, dto.Impressions, dto.EngagementRate);
                await snapshots.AddAsync(snap, ct);
            }

            var recent = await adapter.FetchRecentPostsAsync(account, limit: 25, ct);
            foreach (var rp in recent)
            {
                var existing = await posts.GetByPlatformPostIdAsync(account.Id, rp.PlatformPostId, ct);
                if (existing is null)
                {
                    var p = new Post(account.Id, rp.PlatformPostId, rp.Format, rp.PublishedAt, rp.ContentText);
                    p.SetPermalink(rp.PermalinkUrl);
                    p.SetMedia(rp.MediaUrl);
                    if (rp.RawMetrics is not null) p.UpdateMetrics(rp.RawMetrics, now);
                    await posts.AddAsync(p, ct);
                }
                else if (rp.RawMetrics is not null)
                {
                    existing.UpdateMetrics(rp.RawMetrics, now);
                }
            }

            account.MarkSynced(now);
            await uow.SaveChangesAsync(ct);
            log.LogInformation("Synced metrics for {Platform}:{Handle}", account.Platform, account.Handle);
        }
        catch (PlatformAuthExpiredException ex)
        {
            account.MarkNeedsReauth(ex.Message);
            await uow.SaveChangesAsync(ct);
            log.LogWarning(ex, "Auth expired for {Platform}:{Handle}", account.Platform, account.Handle);
        }
        catch (PlatformAdapterException ex)
        {
            account.MarkError(ex.Message);
            await uow.SaveChangesAsync(ct);
            log.LogWarning(ex, "Adapter error for {Platform}:{Handle} (scope/approval={ScopeIssue})",
                account.Platform, account.Handle, ex.ScopeOrApprovalIssue);
        }
    }
}
