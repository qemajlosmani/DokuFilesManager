using DokuFilesManager.Domain.Entities.Common;
using DokuFilesManager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class VerificationToken : AuditableEntity
{
    [Key]
    public int TokenId { get; set; }
    public int UserId { get; set; }
    public TokenPurpose Purpose { get; set; }
    [DataType("varchar"), MaxLength(500)]
    public string TokenHash { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public bool Revoked { get; set; }
    public string? MetaJson { get; set; }
    public User User { get; set; } = default!;
}
