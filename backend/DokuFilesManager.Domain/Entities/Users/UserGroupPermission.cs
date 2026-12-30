using DokuFilesManager.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class UserGroupPermission : AuditableEntity
{
    [Key]
    public int UserGroupPermissionId { get; set; }
    public int UserGroupId { get; set; }
    public int UserPermissionDefaultTaskId { get; set; }
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public UserGroup UserGroup { get; set; } = default!;
    public UserPermissionDefaultTask UserPermissionDefaultTask { get; set; } = default!;
}