namespace DocumentManagement.Api.Models;

public class Notification
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid? DocumentId { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
