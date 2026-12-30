using DokuFilesManager.Domain.Entities.File;

namespace DokuFilesManager.Application.Abstraction;

public interface IStorageService
{
    Task CreateDirectory(string relativePath, CancellationToken ct = default);
    Task MoveDirectory(string oldRelativePath, string newRelativePath, CancellationToken ct = default);
    Task DeleteDirectory(string relativePath, bool recursive = false, CancellationToken ct = default);
    bool DirectoryExists(string relativePath);
    Task<string> SaveFile(string relativeDirectory, string fileName, Stream content, CancellationToken ct = default);
    Task DeleteFile(string relativeFilePath, CancellationToken ct = default);
    Task MoveFile(string oldRelativeFilePath, string newRelativeFilePath, CancellationToken ct = default);
    bool FileExists(string relativeFilePath);
    string GetAbsolutePath(string relativePath);
    string BuildRelativeFilePath(string relativeDirectory, string fileName);
    Stream OpenRead(string relativeFilePath);

}