using DokuFilesManager.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Users;

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");

        b.HasKey(x => x.UserId);

        b.Property(x => x.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedOnAdd();

        b.Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(150)
            .IsRequired();

        b.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(100);

        b.Property(x => x.Password)
            .HasColumnName("password")
            .HasMaxLength(1000);

        b.Property(x => x.MfaSecret)
            .HasColumnName("mfa_secret")
            .HasMaxLength(500);

        b.Property(x => x.UserGroupId)
            .HasColumnName("user_group_id")
            .IsRequired();

        b.HasIndex(x => x.Email).IsUnique();

        b.HasMany(x => x.RefreshTokens)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.VerificationTokens)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.UserGroup)
            .WithMany()
            .HasForeignKey(x => x.UserGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasColumnType("varchar")
            .HasMaxLength(50);

        b.Property(x => x.FailedLoginCount)
            .HasColumnName("failed_login_count")
            .HasDefaultValue(0);

        b.Property(x => x.LockedUntil)
            .HasColumnName("locked_until");

        b.Property(x => x.MfaEnabled)
            .HasColumnName("mfa_enabled")
            .HasDefaultValue(false);

    }
}