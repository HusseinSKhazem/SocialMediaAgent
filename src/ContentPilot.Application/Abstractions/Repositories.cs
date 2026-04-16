using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using ContentPilot.Domain.Users;

namespace ContentPilot.Application.Abstractions;

public interface IUserProfileRepository
{
    Task<UserProfile?> GetByUserIdAsync(string userId, CancellationToken ct);
    Task AddAsync(UserProfile profile, CancellationToken ct);
}

public interface ISocialAccountRepository
{
    Task<SocialAccount?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<SocialAccount>> ListForUserAsync(string userId, CancellationToken ct);
    Task<IReadOnlyList<SocialAccount>> ListExpiringAsync(DateTimeOffset before, CancellationToken ct);
    Task<SocialAccount?> FindByPlatformUserAsync(string userId, Platform platform, string platformUserId, CancellationToken ct);
    Task AddAsync(SocialAccount account, CancellationToken ct);
}

public interface IAccountMetricSnapshotRepository
{
    Task AddAsync(AccountMetricSnapshot snapshot, CancellationToken ct);
    Task<AccountMetricSnapshot?> GetLatestAsync(Guid socialAccountId, MetricsWindow window, CancellationToken ct);
    Task<IReadOnlyList<AccountMetricSnapshot>> ListLatestForUserAsync(string userId, MetricsWindow window, CancellationToken ct);
}

public interface IPostRepository
{
    Task<Post?> GetByPlatformPostIdAsync(Guid socialAccountId, string platformPostId, CancellationToken ct);
    Task<IReadOnlyList<Post>> ListRecentForUserAsync(string userId, int days, CancellationToken ct);
    Task AddAsync(Post post, CancellationToken ct);
}

public interface ICompetitorRepository
{
    Task<Competitor?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Competitor>> ListForUserAsync(string userId, CancellationToken ct);
    Task AddAsync(Competitor competitor, CancellationToken ct);
}

public interface ICompetitorPostRepository
{
    Task<CompetitorPost?> GetByPlatformPostIdAsync(Guid competitorId, string platformPostId, CancellationToken ct);
    Task AddAsync(CompetitorPost post, CancellationToken ct);
    Task<IReadOnlyList<CompetitorPost>> ListTopForUserAsync(string userId, int days, int take, CancellationToken ct);
}

public interface IDailyBriefRepository
{
    Task<DailyBrief?> GetForDateAsync(string userId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<DailyBrief>> ListRecentAsync(string userId, int take, CancellationToken ct);
    Task AddAsync(DailyBrief brief, CancellationToken ct);
}

public interface IScheduledPostRepository
{
    Task<ScheduledPost?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ScheduledPost>> ListUpcomingForUserAsync(string userId, CancellationToken ct);
    Task AddAsync(ScheduledPost post, CancellationToken ct);
}
