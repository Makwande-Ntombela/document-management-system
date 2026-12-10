using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Models;

public class ApprovalAction
{
    public long Id { get; set; }

    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public ApprovalStage ApprovalStage { get; set; }
    public int SubmissionNumber { get; set; }
    public ApprovalDecision Action { get; set; }
    public string? Comment { get; set; }
    public DateTime ActionDate { get; set; } = DateTime.UtcNow;
}
