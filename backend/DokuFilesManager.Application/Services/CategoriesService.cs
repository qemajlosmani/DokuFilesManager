using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Auth;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Categories;
using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.File;
using DokuFilesManager.Contracts.Storage;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Entities.Storage;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace DokuFilesManager.Application.Services;

public sealed class CategoriesService : ICategoriesService
{
    private readonly DataContext _context;
    private readonly IStorageService _storage;
    private readonly ILogger<CategoriesService> _logger;
    private readonly Channel<int> _extractionQueue;
    private readonly ICategoryAccessHelper _categoryAccess;

    public CategoriesService(DataContext context, IStorageService storage, ILogger<CategoriesService> logger, Channel<int> extractionQueue, ICategoryAccessHelper categoryAccess)
    {
        _context = context;
        _storage = storage;
        _logger = logger;
        _extractionQueue = extractionQueue;
        _categoryAccess = categoryAccess;
    }

    public async Task<List<CategoryNodeResponse>> GetTree(CancellationToken ct = default)
    {
        var allowed = await _categoryAccess.GetAllowedCategoryIds(ct);

        IQueryable<Category> query = _context.categories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name);

        if (allowed is not null)
            query = query.Where(c => allowed.Contains(c.CategoryId));

        var all = await query
            .ProjectToType<CategoryNodeResponse>()
            .ToListAsync(ct);

        return BuildTree(all);
    }
    public async Task<List<CategoryListItemResponse>> GetFlatList(CancellationToken ct = default)
    {
        var allowed = await _categoryAccess.GetAllowedCategoryIds(ct);

        var query = _context.categories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name);

        if (allowed is not null)
            query = query.Where(c => allowed.Contains(c.CategoryId)).OrderBy(c => c.SortOrder).ThenBy(c => c.Name);

        var rows = await query.ProjectToType<CategoryListItemResponse>().ToListAsync(ct);
        var visibleIds = rows.Select(c => c.CategoryId).ToHashSet();
        var childrenByParent = rows.ToLookup(c => VisibleParent(c.ParentId, visibleIds));

        // Parents directly above their children, labelled "Parent > Child".
        var categories = new List<CategoryListItemResponse>(rows.Count);
        void Add(int? parentId, int depth, string prefix)
        {
            foreach (var category in childrenByParent[parentId])
            {
                category.Depth = depth;
                category.FullLabel = prefix + category.Name;
                categories.Add(category);
                Add(category.CategoryId, depth + 1, category.FullLabel + " > ");
            }
        }
        Add(null, 0, string.Empty);

        return categories;
    }
    public async Task<CategoryNodeResponse> GetById(int categoryId, CancellationToken ct = default)
    {
        await EnsureAccess(categoryId, ct);
        var allowed = await _categoryAccess.GetAllowedCategoryIds(ct);

        var category = await _context.categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new KeyNotFoundException($"Category {categoryId} not found.");

        var response = category.Adapt<CategoryNodeResponse>();

        // Populate immediate children (one level only)
        response.Children = await _context.categories
            .AsNoTracking()
            .Where(c => c.ParentId == categoryId && c.IsActive)
            .Where(c => allowed == null || allowed.Contains(c.CategoryId))
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ProjectToType<CategoryNodeResponse>()
            .ToListAsync(ct);

        return response;
    }
    public async Task<CategoryNodeResponse> Create(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            throw new AppException("Category name is required.");

        ValidateFolderName(name);

        // Resolve parent and build the folder path
        string folderPath;

        if (request.ParentId.HasValue)
        {
            await EnsureAccess(request.ParentId.Value, ct);

            var parent = await _context.categories
                .FirstOrDefaultAsync(c => c.CategoryId == request.ParentId.Value && c.IsActive, ct)
                ?? throw new KeyNotFoundException(
                    $"Parent category {request.ParentId} not found or inactive.");

            var siblingExists = await _context.categories
                .AnyAsync(c => c.ParentId == request.ParentId && c.Name == name, ct);

            if (siblingExists)
                throw new AppException(
                    $"A category named '{name}' already exists under '{parent.Name}'.");

            folderPath = $"{parent.FolderPath}/{name}";
        }
        else
        {
            var rootExists = await _context.categories
                .AnyAsync(c => c.ParentId == null && c.Name == name, ct);

            if (rootExists)
                throw new AppException(
                    $"A root-level category named '{name}' already exists.");

            folderPath = name;
        }

        // Defensive path uniqueness check
        var pathTaken = await _context.categories
            .AnyAsync(c => c.FolderPath == folderPath, ct);

        if (pathTaken)
            throw new AppException(
                $"A category with folder path '{folderPath}' already exists.");

        // Save DB row first — if folder creation fails we can roll back the row.
        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var category = request.Adapt<Category>();
            category.Name = name;
            category.FolderPath = folderPath;
            category.Description = request.Description?.Trim();
            category.IsActive = true;

            await _context.categories.AddAsync(category, ct);
            await _context.SaveChangesAsync(ct);

            await _categoryAccess.AddPermissionsForNewCategory(category.CategoryId, category.ParentId, ct);
            await _context.SaveChangesAsync(ct);
            await _storage.CreateDirectory(folderPath, ct);

            await trx.CommitAsync(ct);

            _logger.LogInformation(
                "Category created: {Name} (id={Id}, path={Path})",
                name, category.CategoryId, folderPath);

            return category.Adapt<CategoryNodeResponse>();
        }
        catch
        {
            await trx.RollbackAsync(ct);
            throw;
        }
    }
    public async Task<CategoryNodeResponse> Update(int categoryId, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        await EnsureAccess(categoryId, ct);

        var category = await _context.categories
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new KeyNotFoundException($"Category {categoryId} not found.");

        var oldFolderPath = category.FolderPath;

        var newName = request.Name is null ? category.Name : request.Name.Trim();
        var newParentId = request.ChangeParent ? request.ParentId : category.ParentId;
        var pathChanged = newName != category.Name || newParentId != category.ParentId;

        if (string.IsNullOrWhiteSpace(newName))
            throw new AppException("Category name must not be empty.");

        if (pathChanged)
        {
            ValidateFolderName(newName);

            string? parentPath = null;
            if (newParentId.HasValue)
            {
                await EnsureAccess(newParentId.Value, ct);

                var parent = await _context.categories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CategoryId == newParentId && c.IsActive, ct)
                    ?? throw new KeyNotFoundException($"Parent category {newParentId} not found or inactive.");

                if (parent.CategoryId == categoryId || parent.FolderPath.StartsWith(oldFolderPath + "/", StringComparison.Ordinal))
                    throw new AppException("A category cannot be moved into itself or one of its subcategories.");

                parentPath = parent.FolderPath;
            }

            var newFolderPath = parentPath is null ? newName : $"{parentPath}/{newName}";

            var taken = await _context.categories.AnyAsync(c =>
                c.CategoryId != categoryId &&
                (c.FolderPath == newFolderPath || (c.ParentId == newParentId && c.Name == newName)), ct);

            if (taken)
                throw new AppException($"A category named '{newName}' already exists at the same level.");

            category.Name = newName;
            category.ParentId = newParentId;
            category.FolderPath = newFolderPath;
        }

        // Apply remaining scalar fields via Mapster (IgnoreNullValues)
        var patchConfig = new TypeAdapterConfig();
        patchConfig.NewConfig<UpdateCategoryRequest, Category>()
            .IgnoreNullValues(true)
            .Ignore(dest => dest.Name)       // handled above
            .Ignore(dest => dest.FolderPath) // derived — never mapped directly
            .Ignore(dest => dest.ParentId)   // handled above
            .Ignore(dest => dest.CategoryId)
            .Ignore(dest => dest.created_at)
            .Ignore(dest => dest.created_by_user_id)
            .Ignore(dest => dest.modified_at)
            .Ignore(dest => dest.modified_by_user_id)
            .Ignore(dest => dest.version);

        request.Adapt(category, patchConfig);

        // An empty description clears it; a missing one leaves it as it is.
        if (request.Description is not null)
            category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            if (pathChanged)
            {
                await UpdateDescendantPaths(categoryId, oldFolderPath, category.FolderPath, ct);

                var affectedFiles = await _context.files
                    .Where(f => f.RelativePath.StartsWith(oldFolderPath + "/") || f.RelativePath == oldFolderPath)
                    .ToListAsync(ct);

                foreach (var file in affectedFiles)
                {
                    file.RelativePath = category.FolderPath + file.RelativePath.Substring(oldFolderPath.Length);
                }
            }

            await _context.SaveChangesAsync(ct);

            if (pathChanged)
                await _storage.MoveDirectory(oldFolderPath, category.FolderPath, ct);

            await trx.CommitAsync(ct);

            _logger.LogInformation(
                "Category updated: id={Id}, name={Name}, path={Path}, moved={Moved}",
                categoryId, category.Name, category.FolderPath, pathChanged);

            return category.Adapt<CategoryNodeResponse>();
        }
        catch
        {
            await trx.RollbackAsync(ct);
            throw;
        }
    }
    public async Task<GeneralResponse> Delete(int categoryId, CancellationToken ct = default)
    {
        await EnsureAccess(categoryId, ct);

        var category = await _context.categories
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct)
            ?? throw new KeyNotFoundException($"Category {categoryId} not found.");

        var hasChildren = await _context.categories
            .AnyAsync(c => c.ParentId == categoryId, ct);

        if (hasChildren)
            throw new AppException(
                "Cannot delete a category that has subcategories. Delete or move them first.");

         var hasFiles = await _context.files.AnyAsync(f => f.CategoryId == categoryId, ct);
        if (hasFiles)
            throw new AppException("Cannot delete a category that contains files.");

        var folderPath = category.FolderPath;

        await using var trx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            _context.categories.Remove(category);
            await _context.SaveChangesAsync(ct);

            if (_storage.DirectoryExists(folderPath))
                await _storage.DeleteDirectory(folderPath, recursive: false, ct);

            await trx.CommitAsync(ct);

            _logger.LogInformation("Category deleted: id={Id}, path={Path}", categoryId, folderPath);

            return new GeneralResponse("Category deleted successfully.");
        }
        catch
        {
            await trx.RollbackAsync(ct);
            throw;
        }
    }
    public async Task<StorageSyncReport> SyncStorage(CancellationToken ct = default)
    {
        var storageBasePath = _storage.GetAbsolutePath(string.Empty);

        var report = new StorageSyncReport();

        // We build these lists and populate the report at the end.
        var categoriesCreated = new List<string>();
        var categoriesSkipped = new List<string>();
        var filesImported = new List<string>();
        var filesSkipped = new List<string>();
        var filesIgnoredUnsupported = new List<string>();
        var errors = new List<SyncError>();

        // ── Pre-load existing data once — avoids N+1 lookups ─────────────
        // Key: FolderPath (relative), Value: CategoryId
        var existingCategories = await _context.categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.FolderPath, c => c.CategoryId, ct);

        // Key: RelativePath, Value: (FileId, IsDeleted)
        var existingFiles = await _context.files
            .AsNoTracking()
            .ToDictionaryAsync(
                f => f.RelativePath,
                f => (f.FileId, f.IsDeleted),
                ct);

        // ── Walk the directory tree ───────────────────────────────────────
        // pathToCategoryId keeps track of ids we create during this run so
        // children can resolve their ParentId without another DB round-trip.
        var pathToCategoryId = new Dictionary<string, int>(existingCategories);

        await WalkDirectoryAsync(
            physicalDir: storageBasePath,
            relativePath: string.Empty,          // root has no relative path
            parentId: null,
            pathToCategoryId: pathToCategoryId,
            existingFiles: existingFiles,
            categoriesCreated: categoriesCreated,
            categoriesSkipped: categoriesSkipped,
            filesImported: filesImported,
            filesSkipped: filesSkipped,
            filesIgnoredUnsupported: filesIgnoredUnsupported,
            errors: errors,
            ct: ct);

        var directoriesScanned = categoriesCreated.Count + categoriesSkipped.Count;
        var filesScanned = filesImported.Count + filesSkipped.Count + filesIgnoredUnsupported.Count;

        // ── Detect orphaned DB records ────────────────────────────────────
        var orphans = new List<string>();

        foreach (var (relativePath, (_, isDeleted)) in existingFiles)
        {
            if (isDeleted) continue; // already soft-deleted — not an orphan

            if (!_storage.FileExists(relativePath))
            {
                orphans.Add(relativePath);
                _logger.LogWarning(
                    "Orphaned file record: DB path '{Path}' has no physical counterpart.",
                    relativePath);
            }
        }

        _logger.LogInformation(
            "Storage sync finished. " +
            "Dirs scanned={Dirs}, CatsCreated={CC}, CatsSkipped={CS}, " +
            "FilesScanned={FS}, FilesImported={FI}, FilesSkipped={Fsk}, " +
            "FilesIgnored={FIgn}, Orphans={Orph}, Errors={Err}",
            directoriesScanned, categoriesCreated.Count, categoriesSkipped.Count,
            filesScanned, filesImported.Count, filesSkipped.Count,
            filesIgnoredUnsupported.Count, orphans.Count, errors.Count);

        return new StorageSyncReport
        {
            DirectoriesScanned = directoriesScanned,
            CategoriesCreated = categoriesCreated,
            CategoriesSkipped = categoriesSkipped,
            FilesScanned = filesScanned,
            FilesImported = filesImported,
            FilesSkipped = filesSkipped,
            FilesIgnoredUnsupportedType = filesIgnoredUnsupported,
            OrphanedDbRecords = orphans,
            Errors = errors,
        };
    }

    // Private helpers
    private async Task WalkDirectoryAsync(
    string physicalDir,
    string relativePath,
    int? parentId,
    Dictionary<string, int> pathToCategoryId,
    Dictionary<string, (int FileId, bool IsDeleted)> existingFiles,
    List<string> categoriesCreated,
    List<string> categoriesSkipped,
    List<string> filesImported,
    List<string> filesSkipped,
    List<string> filesIgnoredUnsupported,
    List<SyncError> errors,
    CancellationToken ct)
    {
        // Normalize the physical path once — strips any trailing separator that
        // Directory.EnumerateDirectories can append on Windows, which would make
        // Path.GetFileName return an empty string.
        physicalDir = physicalDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        int? currentCategoryId = parentId;

        if (!string.IsNullOrEmpty(relativePath))
        {
            if (pathToCategoryId.TryGetValue(relativePath, out var existingId))
            {
                categoriesSkipped.Add(relativePath);
                currentCategoryId = existingId;
            }
            else
            {
                // FIX Bug 2: use the already-normalized physicalDir so GetFileName
                // never sees a trailing separator.
                var dirName = Path.GetFileName(physicalDir);

                if (string.IsNullOrWhiteSpace(dirName))
                {
                    errors.Add(new SyncError
                    {
                        Path = relativePath,
                        Message = $"Could not determine directory name from path '{physicalDir}'. Skipping."
                    });
                    _logger.LogWarning("Empty directory name for path '{PhysicalDir}', skipping.", physicalDir);
                    return;
                }

                var category = new Category
                {
                    Name = dirName,
                    FolderPath = relativePath,
                    ParentId = parentId,
                    IsActive = true,
                    Description = null,
                    SortOrder = 0,
                };

                try
                {
                    await _context.categories.AddAsync(category, ct);
                    await _context.SaveChangesAsync(ct);
                    await _categoryAccess.AddPermissionsForNewCategory(category.CategoryId, parentId, ct);
                    await _context.SaveChangesAsync(ct);

                    pathToCategoryId[relativePath] = category.CategoryId;
                    currentCategoryId = category.CategoryId;
                    categoriesCreated.Add(relativePath);

                    _logger.LogInformation(
                        "Category created during sync: '{Path}' (id={Id})",
                        relativePath, category.CategoryId);
                }
                catch (Exception ex)
                {
                    // FIX Bug 1: detach the failed entity so it does not corrupt
                    // the change tracker and cause every subsequent SaveChangesAsync
                    // to re-attempt (and fail on) this same entity.
                    _context.Entry(category).State = EntityState.Detached;

                    errors.Add(new SyncError { Path = relativePath, Message = ex.Message });
                    _logger.LogError(ex, "Failed to create category for '{Path}'", relativePath);
                    return;
                }
            }
        }

        if (currentCategoryId.HasValue)
        {
            IEnumerable<string> physicalFiles;
            try
            {
                physicalFiles = Directory.EnumerateFiles(physicalDir);
            }
            catch (Exception ex)
            {
                errors.Add(new SyncError { Path = physicalDir, Message = $"Cannot enumerate files: {ex.Message}" });
                _logger.LogError(ex, "Cannot enumerate files in '{Dir}'", physicalDir);
                physicalFiles = Array.Empty<string>();
            }

            foreach (var physicalFilePath in physicalFiles)
            {
                if (ct.IsCancellationRequested) break;

                var fileName = Path.GetFileName(physicalFilePath);
                var ext = Path.GetExtension(fileName).ToLowerInvariant();
                var relativePath_file = string.IsNullOrEmpty(relativePath)
                    ? fileName
                    : $"{relativePath}/{fileName}";

                if (!SupportedFileTypes.TryGetMimeType(ext, out var mimeType))
                {
                    filesIgnoredUnsupported.Add(relativePath_file);
                    _logger.LogDebug("Skipping unsupported file type: {Path}", relativePath_file);
                    continue;
                }

                if (existingFiles.TryGetValue(relativePath_file, out var existing))
                {
                    if (!existing.IsDeleted)
                    {
                        filesSkipped.Add(relativePath_file);
                        continue;
                    }

                    try
                    {
                        var dbFile = await _context.files.FindAsync(new object[] { existing.FileId }, ct);
                        if (dbFile is not null)
                        {
                            dbFile.IsDeleted = false;
                            dbFile.DeletedAt = null;
                            dbFile.DeletedByUserId = null;
                            dbFile.ExtractionStatus = FileExtractionStatus.Pending;
                            await _context.SaveChangesAsync(ct);
                            await _extractionQueue.Writer.WriteAsync(dbFile.FileId, ct);
                            filesImported.Add(relativePath_file + " (restored)");
                            _logger.LogInformation("File restored during sync: '{Path}' (id={Id})", relativePath_file, dbFile.FileId);
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add(new SyncError { Path = relativePath_file, Message = ex.Message });
                        _logger.LogError(ex, "Failed to restore file '{Path}'", relativePath_file);
                    }

                    continue;
                }

                var newFile = new Files
                {
                    OriginalFileName = fileName,
                    StoredFileName = fileName,
                    RelativePath = relativePath_file,
                    MimeType = mimeType,
                    Extension = ext,
                    FileSizeBytes = new FileInfo(physicalFilePath).Length,
                    CategoryId = currentCategoryId.Value,
                    Description = null,
                    ExtractionStatus = FileExtractionStatus.Pending,
                    IsDeleted = false,
                };

                try
                {
                    await _context.files.AddAsync(newFile, ct);
                    await _context.SaveChangesAsync(ct);

                    existingFiles[relativePath_file] = (newFile.FileId, false);
                    await _extractionQueue.Writer.WriteAsync(newFile.FileId, ct);
                    filesImported.Add(relativePath_file);

                    _logger.LogInformation(
                        "File imported during sync: '{Path}' (id={Id}, category={CatId})",
                        relativePath_file, newFile.FileId, currentCategoryId.Value);
                }
                catch (Exception ex)
                {
                    // FIX Bug 1: same change tracker cleanup for failed file inserts.
                    _context.Entry(newFile).State = EntityState.Detached;

                    errors.Add(new SyncError { Path = relativePath_file, Message = ex.Message });
                    _logger.LogError(ex, "Failed to import file '{Path}'", relativePath_file);
                }
            }
        }

        IEnumerable<string> subDirs;
        try
        {
            subDirs = Directory.EnumerateDirectories(physicalDir);
        }
        catch (Exception ex)
        {
            errors.Add(new SyncError { Path = physicalDir, Message = $"Cannot enumerate subdirectories: {ex.Message}" });
            _logger.LogError(ex, "Cannot enumerate subdirectories of '{Dir}'", physicalDir);
            return;
        }

        foreach (var subDir in subDirs)
        {
            if (ct.IsCancellationRequested) break;

            var subDirName = Path.GetFileName(subDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var subRelativePath = string.IsNullOrEmpty(relativePath)
                ? subDirName
                : $"{relativePath}/{subDirName}";

            await WalkDirectoryAsync(
                physicalDir: subDir,
                relativePath: subRelativePath,
                parentId: currentCategoryId,
                pathToCategoryId: pathToCategoryId,
                existingFiles: existingFiles,
                categoriesCreated: categoriesCreated,
                categoriesSkipped: categoriesSkipped,
                filesImported: filesImported,
                filesSkipped: filesSkipped,
                filesIgnoredUnsupported: filesIgnoredUnsupported,
                errors: errors,
                ct: ct);
        }
    }
    private async Task UpdateDescendantPaths(int parentCategoryId, string oldParentPath, string newParentPath, CancellationToken ct)
    {
        var children = await _context.categories
            .Where(c => c.ParentId == parentCategoryId)
            .ToListAsync(ct);

        foreach (var child in children)
        {
            var oldChildPath = child.FolderPath;
            child.FolderPath = newParentPath + child.FolderPath[oldParentPath.Length..];

            await UpdateDescendantPaths(child.CategoryId, oldChildPath, child.FolderPath, ct);
        }
    }
    private static List<CategoryNodeResponse> BuildTree(List<CategoryNodeResponse> all)
    {
        var visibleIds = all.Select(c => c.CategoryId).ToHashSet();
        var childrenByParent = all.ToLookup(c => VisibleParent(c.ParentId, visibleIds));

        foreach (var category in all)
            category.Children = childrenByParent[category.CategoryId].ToList();

        return childrenByParent[null].ToList();
    }
    /// <summary>A category whose parent the user may not see is shown at the top level.</summary>
    private static int? VisibleParent(int? parentId, HashSet<int> visibleIds)
        => parentId.HasValue && visibleIds.Contains(parentId.Value) ? parentId : null;
    private async Task EnsureAccess(int categoryId, CancellationToken ct)
    {
        if (!await _categoryAccess.CanAccessCategory(categoryId, ct))
            throw new NotauthorizedException("You do not have access to this category.");
    }
    private static void ValidateFolderName(string name)
    {
        var invalid = new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|', '\0' };
        if (name.IndexOfAny(invalid) >= 0)
            throw new AppException(
                $"Category name contains invalid characters. Avoid: {string.Join(' ', invalid.Where(c => c != '\0'))}");

        if (name.EndsWith('.'))
            throw new AppException("Category name must not end with a dot.");

        if (name.StartsWith('.'))
            throw new AppException("Category name must not start with a dot.");
    }
}