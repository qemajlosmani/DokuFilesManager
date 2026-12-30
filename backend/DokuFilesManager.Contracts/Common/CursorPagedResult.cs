namespace DokuFilesManager.Contracts.Common;

public sealed class CursorPagedResult<T>
{
    public IReadOnlyList<T> Data { get; init; }
    public int PageSize { get; init; }
    public string? NextCursor { get; init; }
    public string? PreviousCursor { get; init; }
    public bool HasNext => NextCursor is not null;
    public bool HasPrevious => PreviousCursor is not null;
    public int TotalCount { get; set; }

    public CursorPagedResult(
        IReadOnlyList<T> data,
        int pageSize,
        string? nextCursor,
        string? previousCursor,
        int totalCount)
    {
        Data = data;
        PageSize = pageSize;
        NextCursor = nextCursor;
        PreviousCursor = previousCursor;
        TotalCount = totalCount;
    }

    public static CursorPagedResult<T> Empty(int pageSize) =>
        new(Array.Empty<T>(), pageSize, null, null, 0);
}