using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DokuFilesManager.Infrastructure.Persistence;

/// <summary>
/// SQLite stores dates without a time zone. All dates are saved in UTC and marked as UTC
/// when read, so the JSON carries a "Z" and browsers show the right local time.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
