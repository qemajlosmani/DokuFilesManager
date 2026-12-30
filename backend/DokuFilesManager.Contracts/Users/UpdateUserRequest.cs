using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Contracts.Users;

public class UpdateUserRequest
{
    [MaxLength(100, ErrorMessage = "Display name cannot exceed 100 characters")]
    public string? DisplayName { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public int? GroupId { get; set; }
}
