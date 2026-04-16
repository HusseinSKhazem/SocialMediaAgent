using ContentPilot.Domain.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContentPilot.Infrastructure.Persistence.Configurations;

public sealed class AccountMetricSnapshotConfiguration : IEntityTypeConfiguration<AccountMetricSnapshot>
{
    public void Configure(EntityTypeBuilder<AccountMetricSnapshot> b)
    {
        b.ToTable("account_metric_snapshots");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.SocialAccountId).HasColumnName("social_account_id");
        b.Property(x => x.Window).HasColumnName("window").HasConversion<int>();
        b.Property(x => x.CapturedAt).HasColumnName("captured_at");
        b.Property(x => x.Followers).HasColumnName("followers");
        b.Property(x => x.Reach).HasColumnName("reach");
        b.Property(x => x.Impressions).HasColumnName("impressions");
        b.Property(x => x.EngagementRate).HasColumnName("engagement_rate");
        b.Property(x => x.Metrics).HasColumnName("metrics").HasColumnType("jsonb");

        b.HasIndex(x => x.SocialAccountId);
        b.HasIndex(x => new { x.SocialAccountId, x.Window, x.CapturedAt });
    }
}
