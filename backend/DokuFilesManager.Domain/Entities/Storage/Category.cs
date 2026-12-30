using DokuFilesManager.Domain.Entities.Common;
using DokuFilesManager.Domain.Entities.File;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Storage;

public class Category : AuditableEntity
{
    [Key]
    public int CategoryId { get; set; }
    public string Name { get; set; } = default!;
    public string FolderPath { get; set; } = default!;
    public string? Description { get; set; }
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
    public Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<Files> Files { get; set; } = new List<Files>();
}