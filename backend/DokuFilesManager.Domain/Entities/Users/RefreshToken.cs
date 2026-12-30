using DokuFilesManager.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Domain.Entities.Users;

public class RefreshToken : AuditableEntity
{
    [Key]
    public int TokenId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = default!;
    [DataType("varchar"), MaxLength(500)]
    public string TokenHash { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public bool Revoked { get; set; }
    [DataType("varchar"), MaxLength(600)]
    public string? MetaJson { get; set; }
}
