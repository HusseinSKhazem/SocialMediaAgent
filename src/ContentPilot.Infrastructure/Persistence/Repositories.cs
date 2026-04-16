using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using ContentPilot.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ContentPilot.Infrastructure.Persistence;

internal sealed class UserProfileRepository(AppDbContext db) : IUserProfileRepository
{
    public Task<UserProfile?> GetByUserIdAsync(string userId, CancellationToken ct) =>
        db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, ct);

    public async Task AddAsync(UserProfile profile, CancellationToken ct)
    {
        await db.UserProfiles.AddAsync(profile, ct);
    }
}

internal sealed class SocialAccountRepository(AppDbContext db) : ISocialAccountRepository
{
    public Task<SocialAccount?> GetAsync(Guid id, CancellationToken ct) =>
        db.SocialAccounts.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<SocialAccount>> ListForUserAsync(string userId, CancellationToken ct) =>
        await db.SocialAccounts.AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.Platform).ToListAsync(ct);

    public async Task<IReadOnlyList<SocialAccount>> ListExpiringAsync(DateTimeOffset before, CancellationToken ct) =>
        await db.SocialAccounts.Where(x => x.Status == AccountStatus.Active && x.Token.ExpiresAt != null && x.Token.ExpiresAt < before).ToListAsync(ct);

    public Task<SocialAccount?> FindByPlatformUserAsync(string userId, Platform platform, string platformUserId, CancellationToken ct) =>
        db.SocialAccounts.FirstOrDefaultAsync(x => x.UserId == userId && x.Platform == platform && x.PlatformUserId == platformUserId, ct);

    public async Task AddAsync(SocialAccount account, CancellationToken ct) =>
        await db.SocialAccounts.AddAsync(account, ct);
}

internal sealed class AccountMetricSnapshotRepository(AppDbContext db) : IAccountMetricSnapshotRepository
{
    public async Task AddAsync(AccountMetricSnapshot snapshot, CancellationToken ct) =>
        await db.AccountMetricSnapshots.AddAsync(snapshot, ct);

    public Task<AccountMetricSnapshot?> GetLatestAsync(Guid socialAccountId, MetricsWindow window, CancellationToken ct) =>
        db.AccountMetricSnapshots.AsNoTracking()
            .Where(x => x.SocialAccountId == socialAccountId && x.Window == window)
            .OrderByDescending(x => x.CapturedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AccountMetricSnapshot>> ListLatestForUserAsync(string userId, MetricsWindow window, CancellationToken ct)
    {
        var accountIds = await db.SocialAccounts.Where(x => x.UserId == userId).Select(x => x.Id).ToListAsync(ct);
        if (accountIds.Count == 0) return Array.Empty<AccountMetricSnapshot>();

        var snaps = await db.AccountMetricSnapshots.AsNoTracking()
            .Where(x => accountIds.Contains(x.SocialAccountId) && x.Window == window)
            .ToListAsync(ct);

        return snaps
            .GroupBy(x => x.SocialAccountId)
            .Select(g => g.OrderByDescending(x => x.CapturedAt).First())
            .ToList();
    }
}

internal sealed class PostRepository(AppDbContext db) : IPostRepository
{
    public Task<Post?> GetByPlatformPostIdAsync(Guid socialAccountId, string platformPostId, CancellationToken ct) =>
        db.Posts.FirstOrDefaultAsync(x => x.SocialAccountId == socialAccountId && x.PlatformPostId == platformPostId, ct);

    public async Task<IReadOnlyList<Post>> ListRecentForUserAsync(string userId, int days, CancellationToken ct)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        var accountIds = await db.SocialAccounts.Where(x => x.UserId == userId).Select(x => x.Id).ToListAsync(ct);
        return await db.Posts.AsNoTracking()
            .Where(x => accountIds.Contains(x.SocialAccountId) && x.PublishedAt >= cutoff)
            .OrderByDescending(x => x.PublishedAt)
            .Take(100)
            .ToListAsync(ct);
    }

    public async Task AddAsync(Post post, CancellationToken ct) => await db.Posts.AddAsync(post, ct);
}

internal sealed class CompetitorRepository(AppDbContext db) : ICompetitorRepository
{
    public Task<Competitor?> GetAsync(Guid id, CancellationToken ct) =>
        db.Competitors.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Competitor>> ListForUserAsync(string userId, CancellationToken ct) =>
        await db.Competitors.AsNoTracking().Where(x => x.UserId == userId).ToListAsync(ct);

    public async Task AddAsync(Competitor competitor, CancellationToken ct) =>
        await db.Competitors.AddAsync(competitor, ct);
}

internal sealed class CompetitorPostRepository(AppDbContext db) : ICompetitorPostRepository
{
    public Task<CompetitorPost?> GetByPlatformPostIdAsync(Guid competitorId, string platformPostId, CancellationToken ct) =>
        db.CompetitorPosts.FirstOrDefaultAsync(x => x.CompetitorId == competitorId && x.PlatformPostId == platformPostId, ct);

    public async Task AddAsync(CompetitorPost post, CancellationToken ct) =>
        await db.CompetitorPosts.AddAsync(post, ct);

    public async Task<IReadOnlyList<CompetitorPost>> ListTopForUserAsync(string userId, int days, int take, CancellationToken ct)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        var competitorIds = await db.Competitors.Where(x => x.UserId == userId).Select(x => x.Id).ToListAsync(ct);
        if (competitorIds.Count == 0) return Array.Empty<CompetitorPost>();

        return await db.CompetitorPosts.AsNoTracking()
            .Where(x => competitorIds.Contains(x.CompetitorId) && x.PublishedAt >= cutoff)
            .OrderByDescending(x => x.EngagementVelocity)
            .Take(take)
            .ToListAsync(ct);
    }
}

internal sealed class DailyBriefRepository(AppDbContext db) : IDailyBriefRepository
{
    public Task<DailyBrief?> GetForDateAsync(string userId, DateOnly date, CancellationToken ct) =>
        db.DailyBriefs.FirstOrDefaultAsync(x => x.UserId == userId && x.BriefDate == date, ct);

    public async Task<IReadOnlyList<DailyBrief>> ListRecentAsync(string userId, int take, CancellationToken ct) =>
        await db.DailyBriefs.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.BriefDate)
            .Take(take)
            .ToListAsync(ct);

    public async Task AddAsync(DailyBrief brief, CancellationToken ct) =>
        await db.DailyBriefs.AddAsync(brief, ct);
}

internal sealed class ScheduledPostRepository(AppDbContext db) : IScheduledPostRepository
{
    public Task<ScheduledPost?> GetAsync(Guid id, CancellationToken ct) =>
        db.ScheduledPosts.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<ScheduledPost>> ListUpcomingForUserAsync(string userId, CancellationToken ct) =>
        await db.ScheduledPosts.AsNoTracking()
            .Where(x => x.UserId == userId && (x.Status == ScheduledPostStatus.Pending || x.Status == ScheduledPostStatus.Publishing))
            .OrderBy(x => x.ScheduledFor)
            .ToListAsync(ct);

    public async Task AddAsync(ScheduledPost post, CancellationToken ct) =>
        await db.ScheduledPosts.AddAsync(post, ct);
}
