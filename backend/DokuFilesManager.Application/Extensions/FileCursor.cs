using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using System.Text.Json;
using DokuFilesManager.Contracts.File;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DokuFilesManager.Application.Extensions;

/// <summary>
/// Keyset paging for file lists. The cursor holds the sort value and the id of the last
/// row, so every sort order pages without repeating or skipping files.
/// </summary>
public static class FileCursor
{
    private const string NoCase = "NOCASE";

    private sealed record Position(string Value, int Id);

    public static IQueryable<Files> SortAndSeek(
        this IQueryable<Files> query, string? sortBy, string? cursor, CursorDirection direction)
    {
        var position = Decode(cursor);
        var ascending = sortBy is "oldest" or "name_asc" or "smallest";

        // Going back reads the rows before the cursor in reverse; the caller turns them around again.
        if (position is not null && direction == CursorDirection.Previous)
            ascending = !ascending;

        return sortBy switch
        {
            "newest" or "oldest" => ByDate(query, position, ascending),
            "name_asc" => ByName(query, position, ascending),
            "largest" or "smallest" => BySize(query, position, ascending),
            _ => ById(query, position, ascending)
        };
    }

    public static string Encode(FileListItemResponse file, string? sortBy)
    {
        var value = sortBy switch
        {
            "newest" or "oldest" => file.CreatedAt.Ticks.ToString(CultureInfo.InvariantCulture),
            "name_asc" => file.OriginalFileName,
            "largest" or "smallest" => file.FileSizeBytes.ToString(CultureInfo.InvariantCulture),
            _ => string.Empty
        };

        return Convert.ToHexString(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Position(value, file.FileId))));
    }

    private static Position? Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor)) return null;

        try
        {
            return JsonSerializer.Deserialize<Position>(Encoding.UTF8.GetString(Convert.FromHexString(cursor)));
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return null;
        }
    }

    private static IQueryable<Files> ById(IQueryable<Files> query, Position? p, bool ascending)
    {
        if (p is not null)
            query = ascending ? query.Where(f => f.FileId > p.Id) : query.Where(f => f.FileId < p.Id);

        return Order(query, f => f.FileId, ascending);
    }

    private static IQueryable<Files> ByDate(IQueryable<Files> query, Position? p, bool ascending)
    {
        if (p is not null && long.TryParse(p.Value, CultureInfo.InvariantCulture, out var ticks))
        {
            var date = new DateTime(ticks, DateTimeKind.Utc);
            query = ascending
                ? query.Where(f => f.created_at > date || (f.created_at == date && f.FileId > p.Id))
                : query.Where(f => f.created_at < date || (f.created_at == date && f.FileId < p.Id));
        }

        return Order(query, f => f.created_at, ascending);
    }

    private static IQueryable<Files> BySize(IQueryable<Files> query, Position? p, bool ascending)
    {
        if (p is not null && long.TryParse(p.Value, CultureInfo.InvariantCulture, out var size))
        {
            query = ascending
                ? query.Where(f => f.FileSizeBytes > size || (f.FileSizeBytes == size && f.FileId > p.Id))
                : query.Where(f => f.FileSizeBytes < size || (f.FileSizeBytes == size && f.FileId < p.Id));
        }

        return Order(query, f => f.FileSizeBytes, ascending);
    }

    private static IQueryable<Files> ByName(IQueryable<Files> query, Position? p, bool ascending)
    {
        if (p is not null)
        {
            var name = p.Value;
            query = ascending
                ? query.Where(f => string.Compare(EF.Functions.Collate(f.OriginalFileName, NoCase), name) > 0 ||
                                   (EF.Functions.Collate(f.OriginalFileName, NoCase) == name && f.FileId > p.Id))
                : query.Where(f => string.Compare(EF.Functions.Collate(f.OriginalFileName, NoCase), name) < 0 ||
                                   (EF.Functions.Collate(f.OriginalFileName, NoCase) == name && f.FileId < p.Id));
        }

        return Order(query, f => EF.Functions.Collate(f.OriginalFileName, NoCase), ascending);
    }

    private static IQueryable<Files> Order<TKey>(IQueryable<Files> query, Expression<Func<Files, TKey>> key, bool ascending)
        => ascending
            ? query.OrderBy(key).ThenBy(f => f.FileId)
            : query.OrderByDescending(key).ThenByDescending(f => f.FileId);
}
