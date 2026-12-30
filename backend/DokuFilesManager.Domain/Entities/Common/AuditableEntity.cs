namespace DokuFilesManager.Domain.Entities.Common;

public abstract class AuditableEntity
{
    public DateTime created_at { get; set; }
    public int? created_by_user_id { get; set; }
    public DateTime? modified_at { get; set; }
    public int? modified_by_user_id { get; set; }
    public long version { get; set; }

}