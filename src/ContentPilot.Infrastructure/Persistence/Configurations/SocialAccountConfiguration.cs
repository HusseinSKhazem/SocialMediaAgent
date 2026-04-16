using ContentPilot.Domain.Social;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContentPilot.Infrastructure.Persistence.Configurations;

public sealed class SocialAccountConfiguration : IEntityTypeConfiguration<SocialAccount>
{
    public void Configure(EntityTypeBuilder<SocialAccount> b)
    {
        b.ToTable("social_accounts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.Platform).HasColumnName("platform").HasConversion<int>();
        b.Property(x => x.PlatformUserId).HasColumnName("platform_user_id").HasMaxLength(128).IsRequired();
        b.Property(x => x.Handle).HasColumnName("handle").HasMaxLength(128).IsRequired();
        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(256);
        b.Property(x => x.AvatarUrl).HasColumnName("avatar_url").HasMaxLength(1024);
        b.Property(x => x.Status).HasColumnName("status").HasConversion<int>();
        b.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(2048);
        b.Property(x => x.LastSyncAt).HasColumnName("last_sync_at");

        b.OwnsOne(x => x.Token, t =>
        {
            t.Property(p => p.AccessTokenCipher).HasColumnName("access_token_enc").HasMaxLength(8000).IsRequired();
            t.Property(p => p.RefreshTokenCipher).HasColumnName("refresh_token_enc").HasMaxLength(8000);
            t.Property(p => p.ExpiresAt).HasColumnName("expires_at");
            t.Property(p => p.KeyId).HasColumnName("key_id").HasMaxLength(32).IsRequired();
            t.Property(p => p.Scopes).HasColumnName("scopes").HasMaxLength(1024).IsRequired();
        });

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => new { x.UserId, x.Platform });
        b.HasIndex(x => new { x.Platform, x.PlatformUserId }).IsUnique();
    }
}
