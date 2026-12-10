namespace DocumentManagement.Api.Models;

public class AuditLog
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public Guid? DocumentId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
