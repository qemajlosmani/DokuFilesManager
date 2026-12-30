using DokuFilesManager.Contracts.Common;
using DokuFilesManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.Application.Extensions;

public static class ToCursorPaged
{
    private static readonly HashSet<string> _paginationProps = new(StringComparer.OrdinalIgnoreCase)
    {
        "Cursor", "Direction", "PageSize", "SortBy", "SortDescending"
    };

    public static void ResetCursorIfFiltered<TFilter>(TFilter filter) where TFilter : class
    {
        foreach (var prop in typeof(TFilter).GetProperties())
        {
            if (_paginationProps.Contains(prop.Name)) continue;

            var value = prop.GetValue(filter);
            if (value is null) continue;
            if (value is string s && string.IsNullOrWhiteSpace(s)) continue;
            if (value is System.Collections.IEnumerable e and not string && !e.Cast<object>().Any()) continue;

            var cursorProp = typeof(TFilter).GetProperty("Cursor");
            cursorProp?.SetValue(filter, null);
            return;
        }
    }


    public static async Task<CursorPagedResult<T>> ToCursorPagedAsync<T>(
        this IQueryable<T> query,
        int pageSize,
        string? cursor,
        CursorDirection direction,
        Func<T, string> getCursor,
        CancellationToken ct = default) where T : class
    {
        var take = pageSize + 1;

        var items = await query.Take(take).ToListAsync(ct);

        var hasMore = items.Count > pageSize;
        if (hasMore)
            items.RemoveAt(items.Count - 1);


        if (direction == CursorDirection.Previous)
            items.Reverse();

        string? nextCursor = null;
        string? previousCursor = null;

        if (items.Count > 0)
        {
            if (direction == CursorDirection.Next)
            {
                nextCursor = hasMore ? getCursor(items[^1]) : null;
                previousCursor = cursor is not null ? getCursor(items[0]) : null;
            }
            else
            {
                previousCursor = hasMore ? getCursor(items[0]) : null;
                nextCursor = cursor is not null ? getCursor(items[^1]) : null;
            }
        }

        return new CursorPagedResult<T>(items, pageSize, nextCursor, previousCursor, 0);
    }

}
