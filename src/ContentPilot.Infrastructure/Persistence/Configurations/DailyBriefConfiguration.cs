using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContentPilot.Infrastructure.Persistence.Configurations;

public sealed class DailyBriefConfiguration : IEntityTypeConfiguration<DailyBrief>
{
    public void Configure(EntityTypeBuilder<DailyBrief> b)
    {
        b.ToTable("daily_briefs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.BriefDate).HasColumnName("brief_date");
        b.Property(x => x.Verdict).HasColumnName("verdict").HasConversion<int>();
        b.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.ModelUsed).HasColumnName("model_used").HasMaxLength(128);
        b.Property(x => x.Feedback).HasColumnName("feedback").HasConversion<int>();
        b.Property(x => x.FeedbackNote).HasColumnName("feedback_note").HasMaxLength(2048);
        b.Property(x => x.ActedAt).HasColumnName("acted_at");

        b.HasIndex(x => new { x.UserId, x.BriefDate }).IsUnique();
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}

public sealed class ScheduledPostConfiguration : IEntityTypeConfiguration<ScheduledPost>
{
    public void Configure(EntityTypeBuilder<ScheduledPost> b)
    {
        b.ToTable("scheduled_posts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.SocialAccountId).HasColumnName("social_account_id");
        b.Property(x => x.ScheduledFor).HasColumnName("scheduled_for");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<int>();
        b.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(2048);
        b.Property(x => x.PublishedPostId).HasColumnName("published_post_id").HasMaxLength(128);
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.Attempts).HasColumnName("attempts");

        b.HasIndex(x => new { x.UserId, x.ScheduledFor });
        b.HasIndex(x => new { x.Status, x.ScheduledFor });
    }
}
