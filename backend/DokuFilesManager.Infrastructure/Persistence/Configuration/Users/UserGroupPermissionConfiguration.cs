using DokuFilesManager.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Users;

public class UserGroupPermissionConfiguration : IEntityTypeConfiguration<UserGroupPermission>
{
    public void Configure(EntityTypeBuilder<UserGroupPermission> builder)
    {
        builder.ToTable("user_group_permissions");

        builder.HasKey(x => x.UserGroupPermissionId);

        builder.Property(x => x.UserGroupPermissionId)
            .HasColumnName("user_group_permission_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserGroupId)
            .HasColumnName("user_group_id")
            .IsRequired();

        builder.Property(x => x.UserPermissionDefaultTaskId)
            .HasColumnName("user_permission_default_task_id")
            .IsRequired();

        builder.Property(x => x.CanCreate)
            .HasColumnName("can_create")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CanRead)
            .HasColumnName("can_read")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CanUpdate)
            .HasColumnName("can_update")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CanDelete)
            .HasColumnName("can_delete")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.created_at)
            .HasColumnName("created_at");

        // Relationships
        builder.HasOne(x => x.UserGroup)
            .WithMany(x => x.UserGroupPermissions)
            .HasForeignKey(x => x.UserGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.UserPermissionDefaultTask)
            .WithMany(x => x.UserGroupPermissions)
            .HasForeignKey(x => x.UserPermissionDefaultTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => new { x.UserGroupId, x.UserPermissionDefaultTaskId })
            .IsUnique();

        builder.HasIndex(x => x.UserGroupId);
        builder.HasIndex(x => x.UserPermissionDefaultTaskId);
    }
}