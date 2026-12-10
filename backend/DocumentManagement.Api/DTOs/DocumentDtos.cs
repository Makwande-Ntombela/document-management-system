using DocumentManagement.Api.Models;

namespace DocumentManagement.Api.DTOs;

public record DocumentDto(
    Guid Id,
    string FileName,
    string DocumentType,
    string Status,
    string ProcessingStatus,
    string CurrentApprovalStage,
    string UploadedBy,
    DateTime UploadedAt)
{
    public static DocumentDto From(Document d) => new(
        d.Id,
        d.FileName,
        d.DocumentType.ToString(),
        d.Status.ToString(),
        d.ProcessingStatus.ToString(),
        d.CurrentApprovalStage.ToString(),
        d.UploadedBy.FullName,
        d.UploadedAt);
}