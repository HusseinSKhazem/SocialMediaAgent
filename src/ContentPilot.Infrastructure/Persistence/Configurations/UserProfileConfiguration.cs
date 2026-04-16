using System.Text.Json;
using ContentPilot.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContentPilot.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> b)
    {
        b.ToTable("user_profiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.UserId).IsUnique();
        b.Property(x => x.Niche).HasColumnName("niche").HasMaxLength(120);
        b.Property(x => x.Timezone).HasColumnName("timezone").HasMaxLength(64).IsRequired();

        b.Property(x => x.Voice)
            .HasColumnName("voice")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonContext.Default),
                v => JsonSerializer.Deserialize<VoiceProfile>(v, JsonContext.Default) ?? VoiceProfile.Empty);

        b.Property(x => x.Goals)
            .HasColumnName("goals")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, JsonContext.Default),
                v => JsonSerializer.Deserialize<Goal[]>(v, JsonContext.Default) ?? Array.Empty<Goal>())
            .Metadata.SetValueComparer(JsonContext.ReadOnlyListComparer<Goal>());
    }
}
