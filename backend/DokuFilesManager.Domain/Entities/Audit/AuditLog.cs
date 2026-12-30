namespace DokuFilesManager.Domain.Entities.Audit;

public class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string EntityName { get; set; } = default!;
    public string? EntityId { get; set; }
    public string Action { get; set; } = default!;
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public string? CorrelationId { get; set; }
    public string? RequestId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string? PrevHash { get; set; }
    public string Hash { get; set; } = default!;
}