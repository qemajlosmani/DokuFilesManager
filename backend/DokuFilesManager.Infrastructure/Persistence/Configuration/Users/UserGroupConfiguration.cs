using DokuFilesManager.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Users;

public class UserGroupConfiguration : IEntityTypeConfiguration<UserGroup>
{
    private static readonly DateTime SeedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<UserGroup> builder)
    {
        builder.ToTable("user_groups");

        builder.HasKey(x => x.UserGroupId);

        builder.Property(x => x.UserGroupId)
            .HasColumnName("user_group_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .IsRequired()
            .HasMaxLength(50)
            .HasColumnType("varchar(50)");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(200)
            .HasColumnType("varchar(200)");

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.created_at)
            .HasColumnName("created_at");

        // Relationships
        builder.HasMany(x => x.UserGroupPermissions)
            .WithOne(x => x.UserGroup)
            .HasForeignKey(x => x.UserGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => x.Name)
            .IsUnique();

        builder.HasIndex(x => x.IsActive);


        // Seed-Daten
        builder.HasData(
            new UserGroup
            {
                UserGroupId = 1,
                Name = "Administrator",
                Description = "Administrators",
                IsActive = true,
                created_at = SeedTimestamp,
                version = 1
            },
            new UserGroup
            {
                UserGroupId = 2,
                Name = "User",
                Description = "Regular Users",
                IsActive = true,
                created_at = SeedTimestamp,
                version = 1
            }
        );



    }
}