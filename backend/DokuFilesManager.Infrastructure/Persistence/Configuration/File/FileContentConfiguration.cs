using DokuFilesManager.Domain.Entities.File;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.File;

public class FileContentConfiguration : IEntityTypeConfiguration<FileContent>
{
    public void Configure(EntityTypeBuilder<FileContent> builder)
    {
        builder.ToTable("file_contents");

        builder.HasKey(x => x.FileContentId);

        builder.Property(x => x.FileContentId)
            .HasColumnName("file_content_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.FileId)
            .HasColumnName("file_id")
            .IsRequired();


        builder.Property(x => x.ExtractedText)
            .HasColumnType("TEXT");

        //builder.Property(x => x.ExtractedText)
        //    .HasColumnName("extracted_text")
        //    .HasColumnType("longtext");

        builder.Property(x => x.ExtractedAt)
            .HasColumnName("extracted_at");

        builder.Property(x => x.ExtractionMethod)
            .HasColumnName("extraction_method")
            .HasMaxLength(50)
            .HasColumnType("varchar(50)");

        builder.HasOne(x => x.File)
            .WithOne(x => x.Content)
            .HasForeignKey<FileContent>(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.FileId).IsUnique();
    }
}