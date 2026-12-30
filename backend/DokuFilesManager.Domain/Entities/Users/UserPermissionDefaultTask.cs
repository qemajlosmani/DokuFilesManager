using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class UserPermissionDefaultTask
{
    [Key]
    public int UserPermissionDefaultTaskId { get; set; }

    [DataType("varchar"), MaxLength(100)]
    public string TaskName { get; set; } = null!;

    [DataType("varchar"), MaxLength(100)]
    public string DisplayName { get; set; } = null!;

    [DataType("varchar"), MaxLength(250)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    [DataType("varchar"), MaxLength(100)]
    public string Category { get; set; } = "General";

    public ICollection<UserGroupPermission> UserGroupPermissions { get; set; } = new List<UserGroupPermission>();
}