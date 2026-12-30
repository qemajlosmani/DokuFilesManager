namespace DokuFilesManager.Contracts.File;

/// <summary>
/// The file types the app accepts, keyed by extension. Uploads and the storage sync
/// both use this list. The MIME type always comes from here, because browsers (phones
/// in particular) often send an empty or generic type.
/// </summary>
public static class SupportedFileTypes
{
    private static readonly Dictionary<string, string> MimeByExtension =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".csv"] = "text/csv",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".gif"] = "image/gif",
            [".webp"] = "image/webp",
            [".tiff"] = "image/tiff",
            [".tif"] = "image/tiff",
            [".txt"] = "text/plain",
        };

    public static bool TryGetMimeType(string? extension, out string mimeType)
        => MimeByExtension.TryGetValue(extension ?? string.Empty, out mimeType!);

    public static string Describe()
        => string.Join(", ", MimeByExtension.Keys.Select(e => e.TrimStart('.')));
}
