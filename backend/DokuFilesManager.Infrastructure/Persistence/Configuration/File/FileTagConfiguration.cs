using DokuFilesManager.Domain.Entities.File;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.File;

public class FileTagConfiguration : IEntityTypeConfiguration<FileTag>
{
    public void Configure(EntityTypeBuilder<FileTag> builder)
    {
        builder.ToTable("file_tags");

        builder.HasKey(x => x.FileTagId);

        builder.Property(x => x.FileTagId)
            .HasColumnName("file_tag_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.FileId)
            .HasColumnName("file_id")
            .IsRequired();

        builder.Property(x => x.Tag)
            .HasColumnName("tag")
            .IsRequired()
            .HasMaxLength(100)
            .HasColumnType("varchar(100)");

        // Audit columns
        builder.Property(x => x.created_at).HasColumnName("created_at");
        builder.Property(x => x.created_by_user_id).HasColumnName("created_by_user_id");
        builder.Property(x => x.modified_at).HasColumnName("modified_at");
        builder.Property(x => x.modified_by_user_id).HasColumnName("modified_by_user_id");
        builder.Property(x => x.version).HasColumnName("version");

        // Relationship
        builder.HasOne(x => x.File)
            .WithMany(x => x.Tags)
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);

        // One file cannot have the same tag twice
        builder.HasIndex(x => new { x.FileId, x.Tag }).IsUnique();
        builder.HasIndex(x => x.Tag);
    }
}