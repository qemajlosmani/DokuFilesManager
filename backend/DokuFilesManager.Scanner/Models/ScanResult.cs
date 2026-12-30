namespace DokuFilesManager.Scanner.Models;

public class ScanResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? FileName { get; set; }
    public string? UploadedFileId { get; set; }
    public string? ErrorDetail { get; set; }
}
