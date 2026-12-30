using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.File;

public class DokuFileConfiguration : IEntityTypeConfiguration<Files>
{
    public void Configure(EntityTypeBuilder<Files> builder)
    {
        builder.ToTable("files");

        builder.HasKey(x => x.FileId);

        builder.Property(x => x.FileId)
            .HasColumnName("file_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OriginalFileName)
            .HasColumnName("original_file_name")
            .IsRequired()
            .HasMaxLength(255)
            .HasColumnType("varchar(255)");

        builder.Property(x => x.StoredFileName)
            .HasColumnName("stored_file_name")
            .IsRequired()
            .HasMaxLength(255)
            .HasColumnType("varchar(255)");

        builder.Property(x => x.RelativePath)
            .HasColumnName("relative_path")
            .IsRequired()
            .HasMaxLength(1500);

        builder.Property(x => x.MimeType)
            .HasColumnName("mime_type")
            .IsRequired()
            .HasMaxLength(100)
            .HasColumnType("varchar(100)");

        builder.Property(x => x.Extension)
            .HasColumnName("extension")
            .IsRequired()
            .HasMaxLength(20)
            .HasColumnType("varchar(20)");

        builder.Property(x => x.FileSizeBytes)
            .HasColumnName("file_size_bytes")
            .IsRequired();

        builder.Property(x => x.CategoryId)
            .HasColumnName("category_id")
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(500)
            .HasColumnType("varchar(500)");

        builder.Property(x => x.ExtractionStatus)
            .HasColumnName("extraction_status")
            .HasConversion<string>()
            .HasColumnType("varchar(30)")
            .HasDefaultValue(FileExtractionStatus.Pending);

        // Renamed from ExtractionError + two new tracking columns
        builder.Property(x => x.ExtractionErrorMessage)
            .HasColumnName("extraction_error_message")
            .HasMaxLength(500)
            .HasColumnType("varchar(500)");

        builder.Property(x => x.ExtractionAttemptCount)
            .HasColumnName("extraction_attempt_count")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.ExtractionAttemptedAt)
            .HasColumnName("extraction_attempted_at");

        builder.Property(x => x.Starred)
            .HasColumnName("starred")
            .HasDefaultValue(false);

        builder.Property(x => x.FromScanner)
            .HasColumnName("from_scanner")
            .HasDefaultValue(false);

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(x => x.DeletedByUserId)
            .HasColumnName("deleted_by_user_id");

        // Audit columns from AuditableEntity
        builder.Property(x => x.created_at).HasColumnName("created_at");
        builder.Property(x => x.created_by_user_id).HasColumnName("created_by_user_id");
        builder.Property(x => x.modified_at).HasColumnName("modified_at");
        builder.Property(x => x.modified_by_user_id).HasColumnName("modified_by_user_id");
        builder.Property(x => x.version).HasColumnName("version");

        // Relationships
        builder.HasOne(x => x.Category)
            .WithMany(x => x.Files)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Tags)
            .WithOne(x => x.File)
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Content)
            .WithOne(x => x.File)
            .HasForeignKey<FileContent>(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => x.CategoryId);
        builder.HasIndex(x => x.Extension);
        builder.HasIndex(x => x.IsDeleted);
        builder.HasIndex(x => x.ExtractionStatus);
        builder.HasIndex(x => x.StoredFileName);
        builder.HasIndex(x => x.RelativePath).IsUnique();
    }
}