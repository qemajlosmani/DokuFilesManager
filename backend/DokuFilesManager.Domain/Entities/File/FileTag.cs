using DokuFilesManager.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.File;

public class FileTag : AuditableEntity
{
    [Key]
    public int FileTagId { get; set; }
    public int FileId { get; set; }
    public string Tag { get; set; } = default!;
    public Files File { get; set; } = default!;
}
