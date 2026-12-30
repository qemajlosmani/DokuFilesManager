using DokuFilesManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration;

public class AppSettingConfiguration : IEntityTypeConfiguration<AppSetting>
{
    private static readonly DateTime SeedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<AppSetting> builder)
    {
        builder.ToTable("app_settings");

        builder.HasKey(x => x.Key);

        builder.Property(x => x.Key)
            .HasColumnName("key")
            .HasMaxLength(100)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(x => x.Value)
            .HasColumnName("value")
            .HasColumnType("text");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(255)
            .HasColumnType("varchar(255)");

        builder.Property(x => x.IsEditable)
            .HasColumnName("is_editable")
            .HasDefaultValue(true);

        builder.Property(x => x.IsPublic)
            .HasColumnName("is_public")
            .HasDefaultValue(false);

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(x => x.UpdatedByUserId)
            .HasColumnName("updated_by_user_id");

        builder.HasData(
            new AppSetting { Key = "email.enabled", Value = "true", Description = "Enable or disable all outgoing email sending.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.smtpHost", Value = "", Description = "SMTP server host for outgoing emails.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.smtpPort", Value = "587", Description = "SMTP server port.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.useSsl", Value = "true", Description = "Use STARTTLS when connecting to the SMTP server.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.fromAddress", Value = "", Description = "Sender address used for outgoing emails.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.fromName", Value = "Doku Files Manager", Description = "Display name shown as the sender in outgoing emails.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.username", Value = "", Description = "SMTP authentication username.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "email.password", Value = "", Description = "SMTP authentication password.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "scanner.enabled", Value = "false", Description = "Enable or disable the local scanner integration.", IsEditable = true, IsPublic = true, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "scanner.serviceUrl", Value = "http://localhost:5200", Description = "URL of the local scanner agent service.", IsEditable = true, IsPublic = true, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "storage.rootPath", Value = "", Description = "Root path of the shared Docker volume used for file storage.", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "storage.maxFileSizeMb", Value = "50", Description = "Maximum allowed file upload size in megabytes.", IsEditable = true, IsPublic = true, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "ocr.enabled", Value = "true", Description = "Enable or disable OCR text extraction for images.", IsEditable = true, IsPublic = true, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "ocr.serviceUrl", Value = "http://localhost:5100", Description = "URL of the OCR service (e.g. Tesseract sidecar).", IsEditable = true, IsPublic = false, UpdatedAt = SeedTimestamp },
            new AppSetting { Key = "ocr.supportedExtensions", Value = "jpg,jpeg,png,tiff,bmp", Description = "Comma-separated list of file extensions that trigger OCR.", IsEditable = true, IsPublic = true, UpdatedAt = SeedTimestamp }
        );

    }
}