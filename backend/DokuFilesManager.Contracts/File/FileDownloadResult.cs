namespace DokuFilesManager.Contracts.File;

public class FileDownloadResult
{
    public Stream Stream { get; set; } = default!;
    public string MimeType { get; set; } = default!;
    public string FileName { get; set; } = default!;
    public long FileSizeBytes { get; set; }
}