namespace DokuFilesManager.Contracts.Categories;

public class CategoryNodeResponse
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = default!;
    public string FolderPath { get; set; } = default!;
    public string? Description { get; set; }
    public int? ParentId { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public List<CategoryNodeResponse> Children { get; set; } = new();
}