using DokuFilesManager.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Users;

public class CategoryGroupPermissionConfiguration : IEntityTypeConfiguration<CategoryGroupPermission>
{
    public void Configure(EntityTypeBuilder<CategoryGroupPermission> builder)
    {
        builder.ToTable("category_group_permissions");

        builder.HasKey(x => x.CategoryGroupPermissionId);

        builder.Property(x => x.CategoryGroupPermissionId)
            .HasColumnName("category_group_permission_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserGroupId)
            .HasColumnName("user_group_id")
            .IsRequired();

        builder.Property(x => x.CategoryId)
            .HasColumnName("category_id")
            .IsRequired();

        builder.Property(x => x.CanRead)
            .HasColumnName("can_read")
            .IsRequired()
            .HasDefaultValue(true);   // inserting a row means access is granted

        builder.Property(x => x.created_at)
            .HasColumnName("created_at");

        // ── Relationships ─────────────────────────────────────────────────────

        // UserGroup: cascade delete so removing a group cleans up its category rows
        builder.HasOne(x => x.UserGroup)
            .WithMany()                     // UserGroup has no collection for this
            .HasForeignKey(x => x.UserGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // Category FK — no navigation property on CategoryGroupPermission,
        // but EF still enforces the FK and handles cascade at the DB level.
        // Replace "Category" and its namespace with your actual Category entity.
        builder.HasOne<DokuFilesManager.Domain.Entities.Storage.Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // ── Indexes ───────────────────────────────────────────────────────────

        // Unique: a group can only have one row per category
        builder.HasIndex(x => new { x.UserGroupId, x.CategoryId })
            .IsUnique();

        builder.HasIndex(x => x.UserGroupId);
        builder.HasIndex(x => x.CategoryId);
    }
}