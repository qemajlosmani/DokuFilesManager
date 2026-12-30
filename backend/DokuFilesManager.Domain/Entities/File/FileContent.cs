using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.File;

public class FileContent
{
    [Key]
    public int FileContentId { get; set; }
    public int FileId { get; set; }
    public string? ExtractedText { get; set; }
    public DateTime? ExtractedAt { get; set; }
    [DataType("varchar"), MaxLength(50)]
    public string? ExtractionMethod { get; set; }
    public Files File { get; set; } = default!;
}
