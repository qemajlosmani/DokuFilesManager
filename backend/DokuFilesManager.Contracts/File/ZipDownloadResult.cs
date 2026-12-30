namespace DokuFilesManager.Contracts.File;

public sealed class ZipDownloadResult
{
    public Stream Stream { get; init; } = Stream.Null;
    public string FileName { get; init; } = "files.zip";
    public long? SizeBytes { get; init; }
}