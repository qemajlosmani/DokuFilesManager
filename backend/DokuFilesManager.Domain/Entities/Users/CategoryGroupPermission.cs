using DokuFilesManager.Domain.Entities.Common;

namespace DokuFilesManager.Domain.Entities.Users;

public class CategoryGroupPermission : AuditableEntity
{
    public int CategoryGroupPermissionId { get; set; }
    public int UserGroupId { get; set; }
    public int CategoryId { get; set; }
    public bool CanRead { get; set; }
    public UserGroup UserGroup { get; set; } = default!;
}
