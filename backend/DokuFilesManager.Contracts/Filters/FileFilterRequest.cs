using DokuFilesManager.Domain.Enums;

namespace DokuFilesManager.Contracts.Filters;

// FileFilterRequest.cs
public class FileFilterRequest
{
    public string? Search { get; set; }
    public string? Extension { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SortBy { get; set; }
    public string? DateFilter { get; set; }
    public int PageSize { get; set; } = 20;
    public string? Cursor { get; set; }
    public CursorDirection Direction { get; set; } = CursorDirection.Next;
    public FileFilterPreset Preset { get; set; } = FileFilterPreset.None;
}