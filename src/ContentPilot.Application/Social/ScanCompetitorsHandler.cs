using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Domain.Content;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Application.Social;

public sealed class ScanCompetitorsHandler(
    ICompetitorRepository competitors,
    ICompetitorPostRepository competitorPosts,
    IPlatformAdapterFactory adapters,
    ISocialAccountRepository accounts,
    IClock clock,
    IUnitOfWork uow,
    ILogger<ScanCompetitorsHandler> log)
{
    public async Task HandleAsync(string userId, CancellationToken ct)
    {
        var list = await competitors.ListForUserAsync(userId, ct);
        var connected = await accounts.ListForUserAsync(userId, ct);
        var hasAccount = connected.ToDictionary(a => a.Platform);
        var now = clock.UtcNow;

        foreach (var c in list)
        {
            if (!hasAccount.TryGetValue(c.Platform, out var account))
            {
                log.LogDebug("Skipping competitor {Handle}: no connected {Platform} account", c.Handle, c.Platform);
                continue;
            }

            var adapter = adapters.For(c.Platform);
            try
            {
                var remote = await adapter.FetchPublicHandleRecentPostsAsync(c.Handle, c.PlatformUserId, limit: 15, ct);
                foreach (var rp in remote)
                {
                    var existing = await competitorPosts.GetByPlatformPostIdAsync(c.Id, rp.PlatformPostId, ct);
                    var metrics = rp.RawMetrics ?? JsonDocument.Parse("{}");
                    var velocity = ComputeVelocity(metrics, rp.PublishedAt, now);

                    if (existing is null)
                    {
                        var cp = new CompetitorPost(c.Id, rp.PlatformPostId, rp.Format, rp.PublishedAt, rp.ContentText);
                        cp.Update(metrics, JsonDocument.Parse(JsonSerializer.Serialize(new[] { rp.MediaUrl }.Where(u => u is not null))),
                            velocity, rp.PermalinkUrl, now);
                        await competitorPosts.AddAsync(cp, ct);
                    }
                    else
                    {
                        existing.Update(metrics, JsonDocument.Parse(JsonSerializer.Serialize(new[] { rp.MediaUrl }.Where(u => u is not null))),
                            velocity, rp.PermalinkUrl, now);
                    }
                }
                c.MarkScanned(now);
            }
            catch (PlatformAdapterException ex)
            {
                log.LogWarning(ex, "Competitor scan failed for {Handle}@{Platform}", c.Handle, c.Platform);
            }
        }

        await uow.SaveChangesAsync(ct);
    }

    private static double ComputeVelocity(JsonDocument metrics, DateTimeOffset publishedAt, DateTimeOffset now)
    {
        long likes = 0, comments = 0, shares = 0, views = 0;
        if (metrics.RootElement.ValueKind == JsonValueKind.Object)
        {
            if (metrics.RootElement.TryGetProperty("likes", out var l) && l.TryGetInt64(out var lv)) likes = lv;
            if (metrics.RootElement.TryGetProperty("comments", out var c) && c.TryGetInt64(out var cv)) comments = cv;
            if (metrics.RootElement.TryGetProperty("shares", out var s) && s.TryGetInt64(out var sv)) shares = sv;
            if (metrics.RootElement.TryGetProperty("views", out var v) && v.TryGetInt64(out var vv)) views = vv;
        }
        var hours = Math.Max((now - publishedAt).TotalHours, 1.0);
        var weighted = likes + 3 * comments + 5 * shares + 0.05 * views;
        return weighted / hours;
    }
}
