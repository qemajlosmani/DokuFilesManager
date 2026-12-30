using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Auth;
using DokuFilesManager.Contracts.Dashboard;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Entities.Storage;
using DokuFilesManager.Domain.Enums;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.Application.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly DataContext _context;
    private readonly ICategoryAccessHelper _categoryAccess;

    public DashboardService(DataContext context, ICategoryAccessHelper categoryAccess)
    {
        _context = context;
        _categoryAccess = categoryAccess;
    }

    public async Task<DashboardResponse> GetDashboard(CancellationToken ct = default)
    {
        var allowed = await _categoryAccess.GetAllowedCategoryIds(ct);
        IQueryable<Files> files = _context.files.AsNoTracking();
        IQueryable<Category> categories = _context.categories.AsNoTracking().Where(c => c.IsActive);

        if (allowed is not null)
        {
            files = files.Where(f => allowed.Contains(f.CategoryId));
            categories = categories.Where(c => allowed.Contains(c.CategoryId));
        }

        var totalFiles = await files.CountAsync(f => !f.IsDeleted, ct);
        var totalCategories = await categories.CountAsync(ct);
        var ocrIndexed = await files
            .CountAsync(f => !f.IsDeleted && f.ExtractionStatus == FileExtractionStatus.Completed, ct);
        var totalSize = await files
            .Where(f => !f.IsDeleted)
            .SumAsync(f => f.FileSizeBytes, ct);

        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var filesThisMonth = await files
            .CountAsync(f => !f.IsDeleted && f.created_at >= startOfMonth, ct);

        var stats = new DashboardStatsResponse(totalFiles, totalCategories, ocrIndexed, totalSize, filesThisMonth);

        var recentFiles = await files
            .Where(f => !f.IsDeleted)
            .OrderByDescending(f => f.created_at)
            .ThenByDescending(f => f.FileId)
            .Take(5)
            .Select(f => new RecentFileResponse(
                f.FileId,
                f.OriginalFileName,
                f.Extension,
                f.MimeType,
                f.FileSizeBytes,
                f.Category != null ? f.Category.Name : null,
                f.created_at))
            .ToListAsync(ct);


        var duplicateGroups = await files
            .Where(f => !f.IsDeleted)
            .GroupBy(f => f.OriginalFileName)
            .Where(g => g.Count() > 1)
            .Select(g => new
            {
                Count = g.Count() - 1,
                SizeBytes = g.Sum(f => f.FileSizeBytes) - g.Min(f => f.FileSizeBytes)
            })
            .ToListAsync(ct);

        var duplicateCount = duplicateGroups.Sum(g => g.Count);
        var duplicateSizeBytes = duplicateGroups.Sum(g => g.SizeBytes);

        const int uncategorizedCount = 0; // every file has a category (required column)

        var trashFiles = await files
            .Where(f => f.IsDeleted)
            .Select(f => f.FileSizeBytes)
            .ToListAsync(ct);

        var pendingOcrCount = await files
            .CountAsync(f => !f.IsDeleted && f.ExtractionStatus == FileExtractionStatus.Pending, ct);

        var failedOcrCount = await files
            .CountAsync(f => !f.IsDeleted && f.ExtractionStatus == FileExtractionStatus.Failed, ct);

        var health = new FileHealthResponse(
            duplicateCount,
            duplicateSizeBytes,
            uncategorizedCount,
            pendingOcrCount,
            failedOcrCount,
            trashFiles.Count,
            trashFiles.Sum());

        var topCategories = await categories
            .Select(c => new
            {
                c.CategoryId,
                c.Name,
                FileCount = _context.files.Count(f => f.CategoryId == c.CategoryId && !f.IsDeleted)
            })
            .OrderByDescending(c => c.FileCount)
            .Take(4)
            .ToListAsync(ct);

        var maxCount = topCategories.Count > 0 ? topCategories[0].FileCount : 1;

        var topCategoryResponse = topCategories.Select(c => new TopCategoryResponse(
            c.CategoryId,
            c.Name,
            c.FileCount,
            maxCount > 0 ? (int)Math.Round((double)c.FileCount / maxCount * 100) : 0
        )).ToList();

        return new DashboardResponse(stats, recentFiles, health, topCategoryResponse);
    }
}
