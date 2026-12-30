namespace DokuFilesManager.Contracts.Categories;


public class UpdateCategoryRequest
{
    public string? Name { get; set; }

    /// <summary>The new parent, or null for the top level. Only used when <see cref="ChangeParent"/> is true.</summary>
    public int? ParentId { get; set; }
    public bool ChangeParent { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
    public int? SortOrder { get; set; }
}