namespace DokuFilesManager.Contracts.File;

public class FileResponse
{
    public int FileId { get; set; }
    public string OriginalFileName { get; set; } = default!;
    public string StoredFileName { get; set; } = default!;
    public string RelativePath { get; set; } = default!;
    public string MimeType { get; set; } = default!;
    public string Extension { get; set; } = default!;
    public long FileSizeBytes { get; set; }
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? Description { get; set; }
    public string ExtractionStatus { get; set; } = default!;
    public string? ExtractionErrorMessage { get; set; }
    public int ExtractionAttemptCount { get; set; }
    public DateTime? ExtractionAttemptedAt { get; set; }
    public bool Starred { get; set; }
    public bool FromScanner { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}