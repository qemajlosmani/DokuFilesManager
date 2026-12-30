using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DokuFilesManager.Application.Services;

public sealed class StorageService : IStorageService
{
    private readonly IAppSettingsService _appSettings;
    private readonly IOptions<StorageOptions> _storageOptions;
    private readonly ILogger<StorageService> _logger;

    private string BasePath
    {
        get
        {
            var fromDb = _appSettings.GetValue("storage.rootPath")
                .GetAwaiter().GetResult();

            var path = !string.IsNullOrWhiteSpace(fromDb) ? fromDb : _storageOptions.Value.BasePath;

            if (string.IsNullOrWhiteSpace(path))
                throw new AppException(
                    "Storage root path is not configured. " +
                    "Set 'storage.rootPath' in the admin settings or 'Storage:BasePath' in appsettings.json.");

            return path.TrimEnd(Path.DirectorySeparatorChar, '/');
        }
    }

    public StorageService(IAppSettingsService appSettings, IOptions<StorageOptions> storageOptions, ILogger<StorageService> logger)
    {
        _appSettings = appSettings;
        _storageOptions = storageOptions;
        _logger = logger;
    }


    public Task CreateDirectory(string relativePath, CancellationToken ct = default)
    {
        var absolute = GetAbsolutePath(relativePath);

        if (!Directory.Exists(absolute))
        {
            Directory.CreateDirectory(absolute);
            _logger.LogInformation("Directory created: {Path}", absolute);
        }
        else
        {
            _logger.LogDebug("Directory already exists (skipped): {Path}", absolute);
        }

        return Task.CompletedTask;
    }
    public Task MoveDirectory(string oldRelativePath, string newRelativePath, CancellationToken ct = default)
    {
        var oldAbsolute = GetAbsolutePath(oldRelativePath);
        var newAbsolute = GetAbsolutePath(newRelativePath);

        if (!Directory.Exists(oldAbsolute))
        {
            Directory.CreateDirectory(newAbsolute);
            return Task.CompletedTask;
        }

        // On Windows a change of case finds the folder itself; go through a temporary name instead.
        if (string.Equals(oldAbsolute, newAbsolute, StringComparison.OrdinalIgnoreCase))
        {
            var temporary = $"{oldAbsolute}.{Guid.NewGuid():N}";
            Directory.Move(oldAbsolute, temporary);
            oldAbsolute = temporary;
        }

        if (Directory.Exists(newAbsolute))
            throw new AppException($"The folder '{newRelativePath}' already exists on storage.");

        var parentDir = Path.GetDirectoryName(newAbsolute);
        if (!string.IsNullOrWhiteSpace(parentDir) && !Directory.Exists(parentDir))
            Directory.CreateDirectory(parentDir);

        Directory.Move(oldAbsolute, newAbsolute);

        _logger.LogInformation("Directory moved: {Old} → {New}", oldAbsolute, newAbsolute);

        return Task.CompletedTask;
    }
    public Task DeleteDirectory(string relativePath, bool recursive = false, CancellationToken ct = default)
    {
        var absolute = GetAbsolutePath(relativePath);

        if (!Directory.Exists(absolute))
        {
            _logger.LogDebug("Delete skipped — directory not found: {Path}", absolute);
            return Task.CompletedTask;
        }

        if (!recursive)
        {
            var hasContents = Directory.EnumerateFileSystemEntries(absolute).Any();
            if (hasContents)
                throw new AppException(
                    $"Cannot delete non-empty directory '{relativePath}'. " +
                    "Remove or move all contents first, or pass recursive: true.");
        }

        Directory.Delete(absolute, recursive);
        _logger.LogInformation("Directory deleted (recursive={Recursive}): {Path}", recursive, absolute);

        return Task.CompletedTask;
    }
    public bool DirectoryExists(string relativePath)
        => Directory.Exists(GetAbsolutePath(relativePath));
    public async Task<string> SaveFile(string relativeDirectory, string fileName, Stream content, CancellationToken ct = default)
    {
        var absoluteDir = GetAbsolutePath(relativeDirectory);

        if (!Directory.Exists(absoluteDir))
            Directory.CreateDirectory(absoluteDir);

        var relativeFilePath = BuildRelativeFilePath(relativeDirectory, fileName);
        var absoluteFilePath = GetAbsolutePath(relativeFilePath);

        // CreateNew: never overwrite a file that is already there.
        var fileStream = new FileStream(
            absoluteFilePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        try
        {
            await using (fileStream)
                await content.CopyToAsync(fileStream, ct);
        }
        catch
        {
            File.Delete(absoluteFilePath);
            throw;
        }

        _logger.LogInformation("File saved: {Path}", absoluteFilePath);

        return relativeFilePath;
    }
    public Task DeleteFile(string relativeFilePath, CancellationToken ct = default)
    {
        var absolute = GetAbsolutePath(relativeFilePath);

        if (File.Exists(absolute))
        {
            File.Delete(absolute);
            _logger.LogInformation("File deleted: {Path}", absolute);
        }
        else
        {
            _logger.LogDebug("Delete skipped — file not found: {Path}", absolute);
        }

        return Task.CompletedTask;
    }
    public Task MoveFile(string oldRelativeFilePath, string newRelativeFilePath, CancellationToken ct = default)
    {
        var oldAbsolute = GetAbsolutePath(oldRelativeFilePath);
        var newAbsolute = GetAbsolutePath(newRelativeFilePath);

        if (!File.Exists(oldAbsolute))
            throw new FileNotFoundException("The file is missing from storage.");

        var destDir = Path.GetDirectoryName(newAbsolute);
        if (!string.IsNullOrWhiteSpace(destDir) && !Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);

        File.Move(oldAbsolute, newAbsolute, overwrite: false);

        _logger.LogInformation("File moved: {Old} → {New}", oldAbsolute, newAbsolute);

        return Task.CompletedTask;
    }
    public Stream OpenRead(string relativeFilePath)
    {
        var absolute = GetAbsolutePath(relativeFilePath);

        if (!File.Exists(absolute))
            throw new FileNotFoundException("The file is missing from storage.");

        return new FileStream(
            absolute,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);
    }
    public bool FileExists(string relativeFilePath)
        => File.Exists(GetAbsolutePath(relativeFilePath));

    // Path helpers
    public string GetAbsolutePath(string relativePath)
    {
        var normalized = relativePath
            .Replace('\\', '/')
            .TrimStart('/');

        if (normalized.Split('/').Contains(".."))
            throw new AppException(
                $"Path traversal detected in relative path: '{relativePath}'");

        return Path.Combine(BasePath, normalized);
    }
    public string BuildRelativeFilePath(string relativeDirectory, string fileName)
    {
        var dir = relativeDirectory.Replace('\\', '/').Trim('/');
        var file = fileName.Replace('\\', '/').TrimStart('/');
        return $"{dir}/{file}";
    }
}