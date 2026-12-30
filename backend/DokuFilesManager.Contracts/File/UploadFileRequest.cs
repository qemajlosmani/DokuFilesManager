namespace DokuFilesManager.Contracts.File;

public class UploadFileRequest
{
    public Stream FileStream { get; set; } = default!;
    public string OriginalFileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long Length { get; set; }
    public int CategoryId { get; set; }
    public string? Description { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool FromScanner { get; set; } = false;
}