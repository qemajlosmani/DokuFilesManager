namespace DokuFilesManager.Contracts.File;

public class FileStreamResult
{
    public Stream Stream { get; set; } = default!;
    public string MimeType { get; set; } = default!;
    public string FileName { get; set; } = default!;
}