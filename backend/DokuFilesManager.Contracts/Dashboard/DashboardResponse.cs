namespace DokuFilesManager.Contracts.Dashboard;

public record DashboardResponse(
    DashboardStatsResponse Stats,
    List<RecentFileResponse> RecentFiles,
    FileHealthResponse FileHealth,
    List<TopCategoryResponse> TopCategories
// RecentActivity → placeholder (scheduled jobs not implemented yet)
);

public record DashboardStatsResponse(
    int TotalFiles,
    int TotalCategories,
    int OcrIndexedFiles,
    long TotalFileSizeBytes,
    int FilesThisMonth
);

public record RecentFileResponse(
    int FileId,
    string OriginalFileName,
    string Extension,
    string MimeType,
    long FileSizeBytes,
    string? CategoryName,
    DateTime UploadedAt
);

public record FileHealthResponse(
    int DuplicateCount,
    long DuplicateSizeBytes,
    int UncategorizedCount,
    int PendingOcrCount,
    int FailedOcrCount,
    int TrashCount,
    long TrashSizeBytes
);

public record TopCategoryResponse(
    int CategoryId,
    string Name,
    int FileCount,
    int Percentage
);
