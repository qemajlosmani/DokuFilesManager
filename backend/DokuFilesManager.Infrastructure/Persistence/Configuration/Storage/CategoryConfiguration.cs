using DokuFilesManager.Domain.Entities.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Storage;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(x => x.CategoryId);

        builder.Property(x => x.CategoryId)
            .HasColumnName("category_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.FolderPath)
            .HasColumnName("folder_path")
            .IsRequired()
            .HasMaxLength(2500);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(500)
            .HasColumnType("varchar(500)");

        builder.Property(x => x.ParentId)
            .HasColumnName("parent_id");

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.SortOrder)
            .HasColumnName("sort_order")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.created_at)
            .HasColumnName("created_at");

        builder.Property(x => x.created_by_user_id)
            .HasColumnName("created_by_user_id");

        builder.Property(x => x.modified_at)
            .HasColumnName("modified_at");

        builder.Property(x => x.modified_by_user_id)
            .HasColumnName("modified_by_user_id");

        builder.Property(x => x.version)
            .HasColumnName("version");

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Files)
            .WithOne(x => x.Category)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ParentId)
            .HasDatabaseName("ix_categories_parent_id");

        builder.HasIndex(x => x.IsActive)
            .HasDatabaseName("ix_categories_is_active");

        builder.HasIndex(x => x.SortOrder)
            .HasDatabaseName("ix_categories_sort_order");

        builder.HasIndex(x => new { x.ParentId, x.Name })
            .IsUnique()
            .HasDatabaseName("ix_categories_parent_name");
    }
}