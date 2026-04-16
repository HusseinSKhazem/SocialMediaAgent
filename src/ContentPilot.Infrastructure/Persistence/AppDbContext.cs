using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using ContentPilot.Domain.Users;
using ContentPilot.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ContentPilot.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<SocialAccount> SocialAccounts => Set<SocialAccount>();
    public DbSet<AccountMetricSnapshot> AccountMetricSnapshots => Set<AccountMetricSnapshot>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Competitor> Competitors => Set<Competitor>();
    public DbSet<CompetitorPost> CompetitorPosts => Set<CompetitorPost>();
    public DbSet<DailyBrief> DailyBriefs => Set<DailyBrief>();
    public DbSet<ScheduledPost> ScheduledPosts => Set<ScheduledPost>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        builder.HasDefaultSchema("public");
    }
}
