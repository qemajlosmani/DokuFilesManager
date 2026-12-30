namespace DokuFilesManager.Scanner.Models;

public class ScanRequest
{
    public string? DeviceId { get; set; }
    public int Dpi { get; set; } = 300;
    public string ColorMode { get; set; } = "Color";
    public string OutputFormat { get; set; } = "PDF";
    public string BearerToken { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? FileName { get; set; }
    public string ScanSource { get; set; } = "Flatbed";

}