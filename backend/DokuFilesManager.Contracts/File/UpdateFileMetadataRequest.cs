namespace DokuFilesManager.Contracts.File;

public class UpdateFileMetadataRequest
{
    public string? Description { get; set; }
    public List<string> Tags { get; set; } = new();
}