using DokuFilesManager.Contracts.Filters;

namespace DokuFilesManager.Contracts.File;

public class FileSearchRequest : FileFilterRequest
{
    public int? CategoryId { get; set; }
    public bool SearchInContent { get; set; } = true;
}