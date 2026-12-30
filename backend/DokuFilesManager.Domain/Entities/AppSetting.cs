using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DokuFilesManager.Domain.Entities;


public class AppSetting
{
    [Key]
    [DataType("varchar"), MaxLength(100)]
    public string Key { get; set; } = default!;

    [DataType("text")]
    public string? Value { get; set; }

    [DataType("varchar"), MaxLength(255)]
    public string? Description { get; set; }
    public bool IsEditable { get; set; } = true;
    public bool IsPublic { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int? UpdatedByUserId { get; set; }

    /// <summary>Secret values are never sent to the browser or written to the audit log.</summary>
    [NotMapped]
    public bool IsSecret => Key.EndsWith("password", StringComparison.OrdinalIgnoreCase);
}