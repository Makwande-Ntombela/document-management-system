using System.Security.Claims;
using DocumentManagement.Api.Data;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Services;

public class ApprovalWorkflowService(ApplicationDbContext db)
{
    // Returns null when allowed, otherwise the reason it is not
    public async Task<string?> WhyCannotSubmit(
        Document document, string userId, CancellationToken cancellationToken)
    {
        if (document.UploadedByUserId != userId)
            return "Only the uploader can submit this document.";

        if (document.SubmissionNumber > 0 && document.Status != DocumentStatus.Rejected)
            return "This document has already been submitted.";

        if (document.ProcessingStatus != ProcessingStatus.Confirmed)
            return "Check the warnings, then click 'Correct details' and save before submitting.";

        var latest = await db.ExtractionResults
            .Where(x => x.DocumentId == document.Id && x.IsSuccessful)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest?.RawJson is not null &&
            DocumentExtractionService.Parse(latest.RawJson).DocumentKind
                is not ("invoice" or "credit_note"))
            return "This document is neither an invoice nor a credit note.";

        return null;
    }

    public async Task<string?> WhyCannotDecide(
        Document document, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        if (document.SubmissionNumber == 0 || document.Status != DocumentStatus.Pending)
            return "This document is not waiting for approval.";

        var stage = DocumentAccess.ApprovalStageFor(user);

        if (stage != document.CurrentApprovalStage)
            return $"This document is waiting for the {document.CurrentApprovalStage} stage.";

        var userId = user.FindFirst("sub")!.Value;

        // Separation of duties, across all submissions of this document
        var approvedAnotherStage = await db.ApprovalActions.AnyAsync(a =>
            a.DocumentId == document.Id &&
            a.UserId == userId &&
            a.Action == ApprovalDecision.Approved &&
            a.ApprovalStage != stage, cancellationToken);

        return approvedAnotherStage
            ? "You already approved another stage of this document."
            : null;
    }

    public void Submit(Document document, string userId)
    {
        document.SubmissionNumber++;
        document.Status = DocumentStatus.Pending;
        document.CurrentApprovalStage = ApprovalStage.Reviewer;
        document.SubmittedAt = DateTime.UtcNow;

        Audit(userId, document.Id,
            document.SubmissionNumber == 1 ? "Submitted" : "Resubmitted",
            $"Submission {document.SubmissionNumber}");
    }

    public void Decide(Document document, string userId, ApprovalDecision decision, string? comment)
    {
        var stage = document.CurrentApprovalStage;

        db.ApprovalActions.Add(new ApprovalAction
        {
            DocumentId = document.Id,
            UserId = userId,
            ApprovalStage = stage,
            SubmissionNumber = document.SubmissionNumber,
            Action = decision,
            Comment = comment
        });

        if (decision == ApprovalDecision.Rejected)
        {
            document.Status = DocumentStatus.Rejected;
            document.CurrentApprovalStage = ApprovalStage.None;
        }
        else if (stage == ApprovalStage.Finance)
        {
            document.Status = DocumentStatus.Approved;
            document.CurrentApprovalStage = ApprovalStage.None;
        }
        else
        {
            document.CurrentApprovalStage = stage + 1;
        }

        Audit(userId, document.Id, decision.ToString(), $"{stage} stage. {comment}");
    }

    // Admin may finish a document that is waiting for someone else, but never their own upload
    public static bool CanOverride(Document document, ClaimsPrincipal user) =>
        user.IsInRole(Roles.Admin) &&
        document.SubmissionNumber > 0 &&
        document.Status == DocumentStatus.Pending &&
        document.CurrentApprovalStage != ApprovalStage.Finance &&
        document.UploadedByUserId != user.FindFirst("sub")!.Value;

    public void Override(Document document, string userId, ApprovalDecision decision, string reason)
    {
        var stage = document.CurrentApprovalStage;

        db.ApprovalActions.Add(new ApprovalAction
        {
            DocumentId = document.Id,
            UserId = userId,
            ApprovalStage = stage,
            SubmissionNumber = document.SubmissionNumber,
            Action = decision,
            Comment = $"Admin override: {reason}"
        });

        document.Status = decision == ApprovalDecision.Approved
            ? DocumentStatus.Approved
            : DocumentStatus.Rejected;
        document.CurrentApprovalStage = ApprovalStage.None;

        Audit(userId, document.Id, $"AdminOverride{decision}", $"At the {stage} stage. {reason}");
    }

    private void Audit(string userId, Guid documentId, string action, string details) =>
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            DocumentId = documentId,
            Action = action,
            Details = details
        });
}