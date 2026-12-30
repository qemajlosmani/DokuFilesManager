namespace DokuFilesManager.Contracts.Categories;

public class CreateCategoryRequest
{
    public string Name { get; set; } = default!;
    public int? ParentId { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; } = 0;
}