using DokuFilesManager.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class UserGroup : AuditableEntity
{
    /// <summary>Seeded group with full rights.</summary>
    public const int AdministratorsId = 1;

    /// <summary>Seeded group that invited users start in.</summary>
    public const int DefaultId = 2;

    [Key]
    public int UserGroupId { get; set; }
    [DataType("varchar"), MaxLength(50)]
    public string Name { get; set; } = default!;
    [DataType("varchar"), MaxLength(200)]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<UserGroupPermission> UserGroupPermissions { get; set; } = new List<UserGroupPermission>();
}