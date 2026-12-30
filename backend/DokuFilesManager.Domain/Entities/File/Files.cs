using DokuFilesManager.Domain.Entities.Common;
using DokuFilesManager.Domain.Entities.Storage;
using DokuFilesManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.File;

public class Files : AuditableEntity
{
    [Key]
    public int FileId { get; set; }
    public string OriginalFileName { get; set; } = default!;
    public string StoredFileName { get; set; } = default!;
    public string RelativePath { get; set; } = default!;
    public string MimeType { get; set; } = default!;
    public string Extension { get; set; } = default!;
    public long FileSizeBytes { get; set; }
    public int CategoryId { get; set; }
    public string? Description { get; set; }
    public FileExtractionStatus ExtractionStatus { get; set; } = FileExtractionStatus.Pending;
    public bool Starred { get; set; } = false;
    public bool FromScanner { get; set; } = false;
    public string? ExtractionErrorMessage { get; set; }
    public int ExtractionAttemptCount { get; set; } = 0;
    public DateTime? ExtractionAttemptedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public Category Category { get; set; } = default!;
    public ICollection<FileTag> Tags { get; set; } = new List<FileTag>();
    public FileContent? Content { get; set; }
}