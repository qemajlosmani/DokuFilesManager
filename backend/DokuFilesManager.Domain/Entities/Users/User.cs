using DokuFilesManager.Domain.Entities.Common;
using DokuFilesManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class User : AuditableEntity
{
    [Key]
    public int UserId { get; set; }

    [DataType("varchar"), MaxLength(150)]
    public string Email { get; set; } = default!;

    [DataType("varchar"), MaxLength(100)]
    public string? DisplayName { get; set; }

    [DataType("varchar"), MaxLength(1000)]
    public string? Password { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public int UserGroupId { get; set; }
    public int FailedLoginCount { get; set; } = 0;
    public DateTimeOffset? LockedUntil { get; set; }
    public bool MfaEnabled { get; set; } = false;

    [DataType("varchar"), MaxLength(500)]
    public string? MfaSecret { get; set; }

    // Navigation
    public UserGroup UserGroup { get; set; } = default!;
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<VerificationToken> VerificationTokens { get; set; } = new List<VerificationToken>();
}