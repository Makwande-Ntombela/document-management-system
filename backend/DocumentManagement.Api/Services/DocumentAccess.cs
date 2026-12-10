using System.Security.Claims;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Services;

public static class DocumentAccess
{
    // Unsubmitted drafts are visible only to the uploader and Admin
    public static IQueryable<Document> VisibleTo(
        this IQueryable<Document> documents, ClaimsPrincipal user)
    {
        if (user.IsInRole(Roles.Admin))
        {
            return documents;
        }

        var userId = user.FindFirst("sub")!.Value;

        return documents.Where(d => d.SubmissionNumber > 0 || d.UploadedByUserId == userId);
    }

    public static ApprovalStage ApprovalStageFor(ClaimsPrincipal user)
    {
        if (user.IsInRole(Roles.Reviewer)) return ApprovalStage.Reviewer;
        if (user.IsInRole(Roles.Manager)) return ApprovalStage.Manager;
        if (user.IsInRole(Roles.Finance) || user.IsInRole(Roles.Admin)) return ApprovalStage.Finance;

        return ApprovalStage.None;
    }
}
