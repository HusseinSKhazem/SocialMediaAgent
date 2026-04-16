using ContentPilot.Domain.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContentPilot.Infrastructure.Persistence.Configurations;

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> b)
    {
        b.ToTable("posts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.SocialAccountId).HasColumnName("social_account_id");
        b.Property(x => x.PlatformPostId).HasColumnName("platform_post_id").HasMaxLength(128).IsRequired();
        b.Property(x => x.Format).HasColumnName("format").HasConversion<int>();
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.ContentText).HasColumnName("content_text").HasColumnType("text");
        b.Property(x => x.PermalinkUrl).HasColumnName("permalink_url").HasMaxLength(1024);
        b.Property(x => x.MediaUrl).HasColumnName("media_url").HasMaxLength(1024);
        b.Property(x => x.Metrics).HasColumnName("metrics").HasColumnType("jsonb");
        b.Property(x => x.MetricsCapturedAt).HasColumnName("metrics_captured_at");

        b.HasIndex(x => x.SocialAccountId);
        b.HasIndex(x => new { x.SocialAccountId, x.PlatformPostId }).IsUnique();
        b.HasIndex(x => new { x.SocialAccountId, x.PublishedAt });
    }
}

public sealed class CompetitorConfiguration : IEntityTypeConfiguration<ContentPilot.Domain.Social.Competitor>
{
    public void Configure(EntityTypeBuilder<ContentPilot.Domain.Social.Competitor> b)
    {
        b.ToTable("competitors");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.Platform).HasColumnName("platform").HasConversion<int>();
        b.Property(x => x.Handle).HasColumnName("handle").HasMaxLength(128).IsRequired();
        b.Property(x => x.PlatformUserId).HasColumnName("platform_user_id").HasMaxLength(128);
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(1024);
        b.Property(x => x.LastScannedAt).HasColumnName("last_scanned_at");

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => new { x.UserId, x.Platform, x.Handle }).IsUnique();
    }
}

public sealed class CompetitorPostConfiguration : IEntityTypeConfiguration<CompetitorPost>
{
    public void Configure(EntityTypeBuilder<CompetitorPost> b)
    {
        b.ToTable("competitor_posts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.CompetitorId).HasColumnName("competitor_id");
        b.Property(x => x.PlatformPostId).HasColumnName("platform_post_id").HasMaxLength(128).IsRequired();
        b.Property(x => x.Format).HasColumnName("format").HasConversion<int>();
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.ContentText).HasColumnName("content_text").HasColumnType("text");
        b.Property(x => x.PermalinkUrl).HasColumnName("permalink_url").HasMaxLength(1024);
        b.Property(x => x.MediaUrls).HasColumnName("media_urls").HasColumnType("jsonb");
        b.Property(x => x.Metrics).HasColumnName("metrics").HasColumnType("jsonb");
        b.Property(x => x.MetricsCapturedAt).HasColumnName("metrics_captured_at");
        b.Property(x => x.EngagementVelocity).HasColumnName("engagement_velocity");

        b.HasIndex(x => x.CompetitorId);
        b.HasIndex(x => new { x.CompetitorId, x.PlatformPostId }).IsUnique();
        b.HasIndex(x => new { x.CompetitorId, x.PublishedAt });
    }
}
