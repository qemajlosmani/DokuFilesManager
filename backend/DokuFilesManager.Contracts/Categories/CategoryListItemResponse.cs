namespace DokuFilesManager.Contracts.Categories;

public class CategoryListItemResponse
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = default!;
    public string FolderPath { get; set; } = default!;
    public int? ParentId { get; set; }
    public bool IsActive { get; set; }
    public int Depth { get; set; }
    public string FullLabel { get; set; } = default!;
}