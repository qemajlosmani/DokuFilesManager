namespace DokuFilesManager.Contracts.Storage;

public sealed class StorageSyncReport
{
    public int DirectoriesScanned { get; init; }
    public List<string> CategoriesCreated { get; init; } = new();
    public List<string> CategoriesSkipped { get; init; } = new();
    public int FilesScanned { get; init; }
    public List<string> FilesImported { get; init; } = new();
    public List<string> FilesSkipped { get; init; } = new();
    public List<string> FilesIgnoredUnsupportedType { get; init; } = new();
    public List<string> OrphanedDbRecords { get; init; } = new();
    public List<SyncError> Errors { get; init; } = new();
    public bool HasErrors => Errors.Count > 0;
    public bool HasOrphans => OrphanedDbRecords.Count > 0;
}

public sealed class SyncError
{
    public string Path { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}