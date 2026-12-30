namespace DokuFilesManager.Scanner.Models;

public class ScanOnlyRequest
{
    public string? DeviceId { get; set; }
    public int Dpi { get; set; } = 300;
    public string ColorMode { get; set; } = "Color";
    public string OutputFormat { get; set; } = "PDF";
    public string ScanSource { get; set; } = "Flatbed";

}

public class ScanOnlyResult
{
    public bool Success { get; set; }
    public string? TempFileId { get; set; }
    public string? FileName { get; set; }
    public string? PreviewBase64 { get; set; }
    public int PageCount { get; set; }
    public string? ErrorDetail { get; set; }
}