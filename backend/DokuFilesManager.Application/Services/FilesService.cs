using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Auth;
using DokuFilesManager.Application.Email;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.Email;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.File;
using DokuFilesManager.Contracts.Filters;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Entities.Storage;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.IO.Compression;
using System.Threading.Channels;

namespace DokuFilesManager.Application.Services;

public sealed class FilesService : IFilesService
{
    private readonly DataContext _context;
    private readonly IStorageService _storage;
    private readonly IUserContext _userContext;
    private readonly Channel<int> _extractionQueue;
    private readonly ILogger<FilesService> _logger;
    private readonly IEmailService _emailService;
    private readonly ICategoryAccessHelper _categoryAccess;
    private readonly IAppSettingsService _appSettings;

    // The Windows set, so that storage made on Linux can also be opened on Windows.
    private const string InvalidNameChars = "\\/:*?\"<>|";
    private const int MaxBaseNameLength = 200;

    private static readonly string[] SpreadsheetExtensions = [".xlsx", ".xls", ".csv"];

    private static readonly string[] ImageExtensions =
        [".jpg", ".jpeg", ".png", ".gif", ".webp", ".tiff", ".tif", ".bmp", ".svg"];

    public FilesService(DataContext context, IStorageService storage, IUserContext userContext, Channel<int> extractionQueue,
        ILogger<FilesService> logger, IEmailService emailService, ICategoryAccessHelper categoryAccessHelper,
        IAppSettingsService appSettings)
    {
        _context = context;
        _storage = storage;
        _userContext = userContext;
        _extractionQueue = extractionQueue;
        _logger = logger;
        _emailService = emailService;
        _categoryAccess = categoryAccessHelper;
        _appSettings = appSettings;
    }

    public async Task<FileResponse> Upload(UploadFileRequest request, CancellationToken ct = default)
    {
        if (request.FileStream is null || request.Length == 0)
            throw new AppException("No file was provided or the file is empty.");

        var extension = Path.GetExtension(request.OriginalFileName ?? string.Empty).ToLowerInvariant();

        if (!SupportedFileTypes.TryGetMimeType(extension, out var mimeType))
            throw new AppException($"This file type is not allowed. Allowed types: {SupportedFileTypes.Describe()}.");

        var maxSizeMb = await _appSettings.GetInt("storage.maxFileSizeMb", 100, ct);
        if (maxSizeMb > 0 && request.Length > maxSizeMb * 1024L * 1024L)
            throw new AppException($"The file is larger than the {maxSizeMb} MB limit.");

        var category = await GetAccessibleCategory(request.CategoryId, ct);
        var baseName = CleanBaseName(Path.GetFileNameWithoutExtension(request.OriginalFileName));

        string relativePath;
        string fileName;
        await using (var stream = request.FileStream)
        {
            fileName = await GetFreeFileName(category.FolderPath, baseName, extension, ct);
            relativePath = await _storage.SaveFile(category.FolderPath, fileName, stream, ct);
        }

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        int fileId;
        try
        {
            var file = new Files
            {
                OriginalFileName = fileName,
                StoredFileName = fileName,
                RelativePath = relativePath,
                MimeType = mimeType,
                Extension = extension,
                FileSizeBytes = request.Length,
                CategoryId = request.CategoryId,
                Description = request.Description?.Trim(),
                ExtractionStatus = FileExtractionStatus.Pending,
                FromScanner = request.FromScanner
            };

            await _context.files.AddAsync(file, ct);
            await _context.SaveChangesAsync(ct);

            await SyncTags(file.FileId, request.Tags, ct);

            await trx.CommitAsync(ct);
            fileId = file.FileId;
        }
        catch
        {
            await trx.RollbackAsync(CancellationToken.None);

            // SaveFile never overwrites, so this path was created by this upload.
            try { await _storage.DeleteFile(relativePath, CancellationToken.None); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to clean up orphaned file after upload failure: {Path}", relativePath);
            }

            throw;
        }

        await _extractionQueue.Writer.WriteAsync(fileId, CancellationToken.None);

        return await BuildResponse(fileId, ct);
    }
    public async Task<CursorPagedResult<FileListItemResponse>> GetByCategory(int categoryId, FileFilterRequest filter, CancellationToken ct = default)
    {
        if (!await _categoryAccess.CanAccessCategory(categoryId, ct))
            throw new NotauthorizedException("You do not have access to this category.");

        var categoryPath = await _context.categories
            .AsNoTracking()
            .Where(c => c.CategoryId == categoryId && c.IsActive)
            .Select(c => c.FolderPath)
            .FirstOrDefaultAsync(ct);

        if (categoryPath is null)
        {
            return CursorPagedResult<FileListItemResponse>.Empty(filter.PageSize);
        }

        var categoryIds = await _context.categories
            .AsNoTracking()
            .Where(c =>
                c.IsActive &&
                (
                    c.CategoryId == categoryId ||
                    c.FolderPath.StartsWith(categoryPath + "/")
                ))
            .Select(c => c.CategoryId)
            .ToListAsync(ct);

        var query = (await AccessibleFiles(ct))
            .AsNoTracking()
            .Where(f => categoryIds.Contains(f.CategoryId));

        query = ApplyPreset(query, filter.Preset);
        query = ApplyCommonFilters(query, filter);
        query = ApplyDateFilter(query, filter.DateFilter);

        return await ToPage(query, filter, ct);
    }
    public async Task<FileResponse> GetById(int fileId, CancellationToken ct = default)
    {
        await GetActiveFile(fileId, ct);
        return await BuildResponse(fileId, ct);
    }
    public async Task<FileDownloadResult> Download(int fileId, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        if (!_storage.FileExists(file.RelativePath))
            throw new FileNotFoundException("The file is missing from storage.");

        var stream = _storage.OpenRead(file.RelativePath);

        return new FileDownloadResult
        {
            Stream = stream,
            MimeType = file.MimeType,
            FileName = file.OriginalFileName,
            FileSizeBytes = file.FileSizeBytes
        };
    }
    public async Task<FileResponse> Rename(int fileId, RenameFileRequest request, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        var newBaseName = (request.NewName ?? string.Empty).Trim();

        // The extension is fixed, so accept the name with or without it.
        if (newBaseName.EndsWith(file.Extension, StringComparison.OrdinalIgnoreCase))
            newBaseName = newBaseName[..^file.Extension.Length].TrimEnd();

        if (string.IsNullOrWhiteSpace(newBaseName))
            throw new AppException("New name must not be empty.");

        ValidateFileName(newBaseName);

        var newFileName = $"{newBaseName}{file.Extension}";
        if (newFileName == file.OriginalFileName)
            return await BuildResponse(fileId, ct);

        var oldFileName = file.OriginalFileName;
        var oldRelativePath = file.RelativePath;
        var newRelativePath = CombinePath(GetDirectory(oldRelativePath), newFileName);

        if (await IsPathTaken(newRelativePath, fileId, oldRelativePath, ct))
            throw new AppException($"A file named '{newFileName}' already exists in this category.");

        file.OriginalFileName = newFileName;
        file.StoredFileName = newFileName;
        await SaveWithDiskMove(file, oldRelativePath, newRelativePath, ct);

        _logger.LogInformation("File {FileId} renamed: '{OldName}' → '{NewName}'", fileId, oldFileName, newFileName);

        return await BuildResponse(fileId, ct);
    }
    public async Task<FileResponse> Move(int fileId, MoveFileRequest request, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        if (file.CategoryId == request.TargetCategoryId)
            throw new AppException("File is already in the target category.");

        var targetCategory = await GetAccessibleCategory(request.TargetCategoryId, ct);

        var oldCategoryId = file.CategoryId;
        var oldRelativePath = file.RelativePath;
        var newFileName = await GetFreeFileName(
            targetCategory.FolderPath, Path.GetFileNameWithoutExtension(file.OriginalFileName), file.Extension, ct);

        file.OriginalFileName = newFileName;
        file.StoredFileName = newFileName;
        file.CategoryId = request.TargetCategoryId;
        await SaveWithDiskMove(file, oldRelativePath, CombinePath(targetCategory.FolderPath, newFileName), ct);

        _logger.LogInformation(
            "File {FileId} moved from category {OldCat} to {NewCat}",
            fileId, oldCategoryId, request.TargetCategoryId);

        return await BuildResponse(fileId, ct);
    }
    public async Task<FileResponse> UpdateMetadata(int fileId, UpdateFileMetadataRequest request, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        file.Description = request.Description?.Trim();

        await SyncTags(fileId, request.Tags, ct);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("File {FileId} metadata updated.", fileId);

        return await BuildResponse(fileId, ct);
    }
    public async Task Delete(int fileId, CancellationToken ct = default)
    {
        var file = await (await AccessibleFiles(ct))
            .Include(f => f.Content)
            .Include(f => f.Tags)
            .FirstOrDefaultAsync(f => f.FileId == fileId, ct)
            ?? throw new KeyNotFoundException($"File {fileId} not found.");

        var relativePath = file.RelativePath;

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            _context.files.Remove(file);
            await _context.SaveChangesAsync(ct);

            await _storage.DeleteFile(relativePath, ct);

            await trx.CommitAsync(ct);

            _logger.LogInformation(
                "File {FileId} ('{Name}') permanently deleted by user {UserId}.",
                fileId, file.OriginalFileName, _userContext.CurrentUserId);
        }
        catch
        {
            await trx.RollbackAsync(ct);
            throw;
        }
    }
    public async Task<CursorPagedResult<FileListItemResponse>> Search(FileSearchRequest request, CancellationToken ct = default)
    {
        var query = (await AccessibleFiles(ct)).AsNoTracking();

        if (request.CategoryId.HasValue)
            query = query.Where(f => f.CategoryId == request.CategoryId.Value);

        query = ApplyPreset(query, request.Preset);
        query = ApplyCommonFilters(query, request);

        query = ApplyDateFilter(query, request.DateFilter);

        return await ToPage(query, request, ct);
    }
    public async Task<FileDownloadResult> GetFilePreview(int fileId, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        if (!_storage.FileExists(file.RelativePath))
            throw new FileNotFoundException("The file is missing from storage.");

        var stream = _storage.OpenRead(file.RelativePath);

        return new FileDownloadResult
        {
            Stream = stream,
            MimeType = file.MimeType,
            FileName = file.OriginalFileName,
            FileSizeBytes = file.FileSizeBytes
        };
    }
    public async Task<FileResponse> SetStarred(int fileId, bool starred, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        file.Starred = starred;

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "File {FileId} starred={Starred} by user {UserId}.",
            fileId, starred, _userContext.CurrentUserId);

        return await BuildResponse(fileId, ct);
    }
    public async Task<ZipDownloadResult> DownloadZip(IReadOnlyList<int> fileIds, CancellationToken ct = default)
    {
        if (fileIds is null || fileIds.Count == 0)
            throw new AppException("At least one file ID is required.");

        if (fileIds.Count > 100)
            throw new AppException("Cannot download more than 100 files at once.");

        var files = await (await AccessibleFiles(ct))
            .AsNoTracking()
            .Where(f => fileIds.Contains(f.FileId))
            .Select(f => new { f.FileId, f.OriginalFileName, f.RelativePath })
            .ToListAsync(ct);

        if (files.Count == 0)
            throw new KeyNotFoundException("None of the requested files were found.");

        // A temp file instead of memory: 100 files of 100 MB would not fit in the container.
        var zipStream = new FileStream(
            Path.Combine(Path.GetTempPath(), $"doku_{Guid.NewGuid():N}.zip"),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920,
            FileOptions.Asynchronous | FileOptions.DeleteOnClose);

        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var usedNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                if (!_storage.FileExists(file.RelativePath))
                {
                    _logger.LogWarning(
                        "ZIP: skipping file {FileId} — not found on storage at '{Path}'.",
                        file.FileId, file.RelativePath);
                    continue;
                }

                var entryName = file.OriginalFileName;
                if (usedNames.TryGetValue(entryName, out var count))
                {
                    usedNames[entryName] = ++count;
                    var ext = Path.GetExtension(entryName);
                    var stem = Path.GetFileNameWithoutExtension(entryName);
                    entryName = $"{stem} ({count}){ext}";
                }
                else
                {
                    usedNames[entryName] = 1;
                }

                var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);

                await using var fileStream = _storage.OpenRead(file.RelativePath);
                await using var entryStream = entry.Open();
                await fileStream.CopyToAsync(entryStream, ct);
            }
        }

        zipStream.Position = 0;

        var zipName = $"files_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";

        _logger.LogInformation(
            "ZIP created for {Count} file(s), size={Bytes} bytes.",
            files.Count, zipStream.Length);

        return new ZipDownloadResult
        {
            Stream = zipStream,
            FileName = zipName,
            SizeBytes = zipStream.Length
        };
    }
    public async Task SendFileEmail(int fileId, List<string> to, List<string>? cc, List<string>? bcc, string subject, string? message, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        if (!_storage.FileExists(file.RelativePath))
            throw new FileNotFoundException("The file is missing from storage.");

        var userId = _userContext.CurrentUserId
            ?? throw new UnauthorizedAccessException("User not authenticated.");

        var senderName = await _context.users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.DisplayName ?? u.Email)
            .FirstOrDefaultAsync(ct) ?? "A colleague";

        var bodyText = string.IsNullOrWhiteSpace(message)
            ? $"{senderName} shared a file with you via DokuFilesManager."
            : $"{message}\n\n— Sent by {senderName} via DokuFilesManager";

        var htmlBody = $"""
        <p>{System.Net.WebUtility.HtmlEncode(bodyText).Replace("\n", "<br/>")}</p>
        <hr/>
        <small style="color:#888">Sent via DokuFilesManager</small>
        """;

        using var stream = _storage.OpenRead(file.RelativePath);

        await _emailService.SendAdvancedEmail(
            to, cc, bcc,
            subject,
            htmlBody,
            attachments: new List<EmailAttachment>
            {
            new() { FileName = file.OriginalFileName, Stream = stream }
            },
            ct);

        _logger.LogInformation(
            "File {FileId} sent by email to {Recipients} by user {UserId}.",
            fileId, string.Join(", ", to), userId);
    }
    public async Task<GeneralResponse> RetryExtraction(int fileId, CancellationToken ct = default)
    {
        var file = await GetActiveFile(fileId, ct);

        if (file.ExtractionStatus == FileExtractionStatus.Completed)
            throw new AppException("File already has extracted content.");

        // "Not applicable" can also mean that no text was found, which is worth another try for scans.
        if (file.ExtractionStatus == FileExtractionStatus.NotApplicable &&
            file.Extension != ".pdf" && !ImageExtensions.Contains(file.Extension))
            throw new AppException("This file type does not support text extraction.");

        if (file.ExtractionStatus == FileExtractionStatus.InProgress)
            throw new AppException("Extraction is already running for this file.");

        file.ExtractionStatus = FileExtractionStatus.Pending;
        await _context.SaveChangesAsync(ct);

        await _extractionQueue.Writer.WriteAsync(fileId, ct);

        return new GeneralResponse("Extraction queued.");
    }

    // Private helpers
    private async Task<Files> GetActiveFile(int fileId, CancellationToken ct)
    {
        return await (await AccessibleFiles(ct)).FirstOrDefaultAsync(f => f.FileId == fileId, ct)
            ?? throw new KeyNotFoundException($"File {fileId} not found.");
    }
    /// <summary>Every file lookup goes through this, so no endpoint can skip the category access check.</summary>
    private async Task<IQueryable<Files>> AccessibleFiles(CancellationToken ct)
    {
        var query = _context.files.Where(f => !f.IsDeleted);
        var allowed = await _categoryAccess.GetAllowedCategoryIds(ct);

        return allowed is null ? query : query.Where(f => allowed.Contains(f.CategoryId));
    }
    private async Task<Category> GetAccessibleCategory(int categoryId, CancellationToken ct)
    {
        if (!await _categoryAccess.CanAccessCategory(categoryId, ct))
            throw new NotauthorizedException("You do not have access to this category.");

        return await _context.categories
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId && c.IsActive, ct)
            ?? throw new KeyNotFoundException($"Category {categoryId} not found or inactive.");
    }
    private async Task SaveWithDiskMove(Files file, string oldPath, string newPath, CancellationToken ct)
    {
        file.RelativePath = newPath;

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        await _context.SaveChangesAsync(ct);
        await _storage.MoveFile(oldPath, newPath, ct);

        try
        {
            await trx.CommitAsync(CancellationToken.None);
        }
        catch
        {
            try { await _storage.MoveFile(newPath, oldPath, CancellationToken.None); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to move '{New}' back to '{Old}'", newPath, oldPath);
            }

            throw;
        }
    }
    private async Task<string> GetFreeFileName(string directory, string baseName, string extension, CancellationToken ct)
    {
        for (var i = 1; ; i++)
        {
            var name = i == 1 ? $"{baseName}{extension}" : $"{baseName} ({i}){extension}";

            if (!await IsPathTaken(CombinePath(directory, name), null, null, ct))
                return name;
        }
    }
    private async Task<bool> IsPathTaken(string relativePath, int? ignoreFileId, string? ignorePath, CancellationToken ct)
    {
        if (await _context.files.AnyAsync(f => f.RelativePath == relativePath && f.FileId != ignoreFileId, ct))
            return true;

        // On Windows "a.pdf" and "A.pdf" are the same file, so a change of case must not collide with itself.
        return !string.Equals(relativePath, ignorePath, StringComparison.OrdinalIgnoreCase)
            && _storage.FileExists(relativePath);
    }
    private static string GetDirectory(string relativePath)
    {
        var slash = relativePath.LastIndexOf('/');
        return slash < 0 ? string.Empty : relativePath[..slash];
    }
    private static string CombinePath(string directory, string fileName)
        => string.IsNullOrEmpty(directory) ? fileName : $"{directory}/{fileName}";
    private async Task<FileResponse> BuildResponse(int fileId, CancellationToken ct)
    {
        var file = await _context.files
            .AsNoTracking()
            .Include(f => f.Tags)
            .Include(f => f.Category)
            .FirstOrDefaultAsync(f => f.FileId == fileId && !f.IsDeleted, ct)
            ?? throw new KeyNotFoundException($"File {fileId} not found.");

        var response = file.Adapt<FileResponse>();
        response.Tags = file.Tags.Select(t => t.Tag).ToList();
        response.ExtractionStatus = file.ExtractionStatus.ToString();
        response.CategoryName = file.Category?.Name;
        response.CreatedAt = file.created_at;
        response.ModifiedAt = file.modified_at;

        return response;
    }
    private static async Task<CursorPagedResult<FileListItemResponse>> ToPage(IQueryable<Files> query, FileFilterRequest filter, CancellationToken ct)
    {
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);
        var totalCount = await query.CountAsync(ct);

        var page = await query
            .SortAndSeek(filter.SortBy, filter.Cursor, filter.Direction)
            .ProjectToType<FileListItemResponse>()
            .ToCursorPagedAsync(
                pageSize,
                filter.Cursor,
                filter.Direction,
                f => FileCursor.Encode(f, filter.SortBy),
                ct);

        return new CursorPagedResult<FileListItemResponse>(
            page.Data, page.PageSize, page.NextCursor, page.PreviousCursor, totalCount);
    }
    private static IQueryable<Files> ApplyPreset(IQueryable<Files> query, FileFilterPreset preset) => preset switch
    {
        FileFilterPreset.Starred => query.Where(f => f.Starred),
        FileFilterPreset.Spreadsheets => query.Where(f => SpreadsheetExtensions.Contains(f.Extension)),
        FileFilterPreset.Images => query.Where(f => ImageExtensions.Contains(f.Extension)),
        FileFilterPreset.Scanned => query.Where(f =>
                                            f.ExtractionStatus == FileExtractionStatus.Completed &&
                                            f.Content != null &&
                                            f.Content.ExtractedText != null),
        FileFilterPreset.Scanner => query.Where(f => f.FromScanner),
        _ => query,
    };

    private static IQueryable<Files> ApplyCommonFilters(IQueryable<Files> query, FileFilterRequest filter)
    {
        // One extension or several separated by commas: ".doc,.docx"
        var extensions = (filter.Extension ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(e => "." + e.TrimStart('.').ToLowerInvariant())
            .ToList();

        if (extensions.Count > 0)
            query = query.Where(f => extensions.Contains(f.Extension));

        foreach (var tag in filter.Tags.Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0))
            query = query.Where(f => f.Tags.Any(ft => ft.Tag == tag));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();

            query = query.Where(f =>
                (f.OriginalFileName != null && f.OriginalFileName.ToLower().Contains(term)) ||
                f.Tags.Any(t => t.Tag != null && t.Tag.ToLower().Contains(term)) ||
                (f.Content != null &&
                 f.Content.ExtractedText != null &&
                 f.Content.ExtractedText.ToLower().Contains(term)));
        }

        return query;
    }
    private static IQueryable<Files> ApplyDateFilter(IQueryable<Files> query, string? dateFilter)
    {
        var today = DateTime.UtcNow.Date;
        DateTime? from = dateFilter switch
        {
            "today" => today,
            "week" => today.AddDays(-7),
            "month" => new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            "year" => new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => null
        };

        return from is null ? query : query.Where(f => f.created_at >= from);
    }
    private async Task SyncTags(int fileId, List<string>? incomingTags, CancellationToken ct)
    {
        var existing = await _context.file_tags
            .Where(t => t.FileId == fileId)
            .ToListAsync(ct);

        if (existing.Count > 0)
            _context.file_tags.RemoveRange(existing);

        var normalized = (incomingTags ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (normalized.Count > 0)
        {
            var tags = normalized.Select(t => new FileTag { FileId = fileId, Tag = t });
            await _context.file_tags.AddRangeAsync(tags, ct);
        }

        await _context.SaveChangesAsync(ct);
    }
    private static string CleanBaseName(string? name)
    {
        var cleaned = string.Concat((name ?? string.Empty).Where(c => !InvalidNameChars.Contains(c) && !char.IsControl(c)))
            .Trim().TrimEnd('.', ' ');

        if (cleaned.Length > MaxBaseNameLength)
            cleaned = cleaned[..MaxBaseNameLength].TrimEnd();

        return cleaned.Length == 0 ? "file" : cleaned;
    }
    private static void ValidateFileName(string name)
    {
        if (name.Any(c => InvalidNameChars.Contains(c) || char.IsControl(c)) || name.EndsWith('.'))
            throw new AppException($"File name contains invalid characters: {name}");

        if (name.Length > MaxBaseNameLength)
            throw new AppException($"File name is too long (at most {MaxBaseNameLength} characters).");
    }
}