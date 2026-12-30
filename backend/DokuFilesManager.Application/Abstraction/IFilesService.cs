using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Contracts.File;
using DokuFilesManager.Contracts.Filters;

namespace DokuFilesManager.Application.Abstraction;

public interface IFilesService
{
    Task<FileResponse> Upload(UploadFileRequest request, CancellationToken ct = default);
    Task<CursorPagedResult<FileListItemResponse>> GetByCategory(int categoryId, FileFilterRequest filter, CancellationToken ct = default);
    Task<FileResponse> GetById(int fileId, CancellationToken ct = default);
    Task<FileDownloadResult> Download(int fileId, CancellationToken ct = default);
    Task<FileResponse> Rename(int fileId, RenameFileRequest request, CancellationToken ct = default);
    Task<FileResponse> Move(int fileId, MoveFileRequest request, CancellationToken ct = default);
    Task<FileResponse> UpdateMetadata(int fileId, UpdateFileMetadataRequest request, CancellationToken ct = default);
    Task Delete(int fileId, CancellationToken ct = default);
    Task<FileResponse> SetStarred(int fileId, bool starred, CancellationToken ct = default);
    Task<CursorPagedResult<FileListItemResponse>> Search(FileSearchRequest request, CancellationToken ct = default);
    Task<FileDownloadResult> GetFilePreview(int fileId, CancellationToken ct = default);
    Task<ZipDownloadResult> DownloadZip(IReadOnlyList<int> fileIds, CancellationToken ct = default);
    Task SendFileEmail(int fileId, List<string> to, List<string>? cc, List<string>? bcc, string subject, string? message, CancellationToken ct = default);

    Task<GeneralResponse> RetryExtraction(int fileId, CancellationToken ct = default);
}
