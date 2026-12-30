namespace DokuFilesManager.Contracts.Permissions;

public class CategoryAccessResponse
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public bool HasAccess { get; set; }
}