using DocumentManagement.Api.Data;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApprovalsController(
    ApplicationDbContext db,
    ApprovalWorkflowService workflow,
    NotificationService notifications) : ControllerBase
{
    private const string Approvers = "Admin,Reviewer,Manager,Finance";

    private string UserId => User.FindFirst("sub")!.Value;

    // Documents waiting for the signed-in user
    [HttpGet]
    [Authorize(Roles = Approvers)]
    public async Task<IActionResult> Queue(CancellationToken cancellationToken)
    {
        var userId = UserId;
        var stage = DocumentAccess.ApprovalStageFor(User);

        var documents = await db.Documents
            .Where(d => d.SubmissionNumber > 0 &&
                d.Status == DocumentStatus.Pending &&
                d.CurrentApprovalStage == stage &&
                !d.ApprovalActions.Any(a =>
                    a.UserId == userId &&
                    a.Action == ApprovalDecision.Approved &&
                    a.ApprovalStage != stage))
            .Include(d => d.UploadedBy)
            .OrderBy(d => d.SubmittedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var flagged = (await db.DuplicateMatches
            .Select(m => m.DocumentId)
            .ToListAsync(cancellationToken)).ToHashSet();

        return Ok(documents.Select(d =>
            DocumentDto.From(d) with { IsPossibleDuplicate = flagged.Contains(d.Id) }));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> State(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        var submitProblem = await workflow.WhyCannotSubmit(document, UserId, cancellationToken);
        var decideProblem = await workflow.WhyCannotDecide(document, User, cancellationToken);

        var actions = await db.ApprovalActions
            .Where(a => a.DocumentId == id)
            .Include(a => a.User)
            .OrderBy(a => a.ActionDate)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var isUploadersTurn = document.UploadedByUserId == UserId &&
            (document.SubmissionNumber == 0 || document.Status == DocumentStatus.Rejected);
        var isPending = document.SubmissionNumber > 0 && document.Status == DocumentStatus.Pending;

        return Ok(new ApprovalStateDto(
            document.CurrentApprovalStage.ToString(),
            document.SubmissionNumber,
            submitProblem is null,
            isUploadersTurn ? submitProblem : null,
            decideProblem is null,
            isPending ? decideProblem : null,
            actions.Select(a => new HistoryDto(
                a.SubmissionNumber, a.ApprovalStage.ToString(), a.Action.ToString(),
                a.User.FullName, a.Comment, a.ActionDate)).ToList(),
            ApprovalWorkflowService.CanOverride(document, User)));
    }

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        var problem = await workflow.WhyCannotSubmit(document, UserId, cancellationToken);
        if (problem is not null) return Invalid(problem);

        workflow.Submit(document, UserId);
        await notifications.AddAsync(document, UserId, null, cancellationToken);

        return await Save(cancellationToken);
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = Approvers)]
    public Task<IActionResult> Approve(
        Guid id, DecisionRequest request, CancellationToken cancellationToken) =>
        Decide(id, request, ApprovalDecision.Approved, cancellationToken);

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = Approvers)]
    public Task<IActionResult> Reject(
        Guid id, DecisionRequest request, CancellationToken cancellationToken) =>
        Decide(id, request, ApprovalDecision.Rejected, cancellationToken);

    private async Task<IActionResult> Decide(
        Guid id, DecisionRequest request, ApprovalDecision decision,
        CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        var problem = await workflow.WhyCannotDecide(document, User, cancellationToken);
        if (problem is not null) return Invalid(problem);

        if (request.SubmissionNumber != document.SubmissionNumber ||
            request.Stage != document.CurrentApprovalStage.ToString())
            return Invalid("This document has changed. Reload the page and check it again.");

        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        if (decision == ApprovalDecision.Rejected && comment is null)
            return Invalid("Give a reason for rejecting.");

        workflow.Decide(document, UserId, decision, comment);
        await notifications.AddAsync(document, UserId, comment, cancellationToken);

        return await Save(cancellationToken);
    }

    [HttpPost("{id:guid}/override")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Override(
        Guid id, OverrideRequest request, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        if (!ApprovalWorkflowService.CanOverride(document, User))
            return Invalid("This document cannot be overridden.");

        if (request.SubmissionNumber != document.SubmissionNumber ||
            request.Stage != document.CurrentApprovalStage.ToString())
            return Invalid("This document has changed. Reload the page and check it again.");

        if (!Enum.TryParse<ApprovalDecision>(request.Decision, out var decision) ||
            !Enum.IsDefined(decision))
            return Invalid("Choose approve or reject.");

        var reason = request.Comment.Trim();

        var waitingAt = document.CurrentApprovalStage;

        workflow.Override(document, UserId, decision, reason);
        await notifications.AddOverrideAsync(document, UserId, waitingAt, reason, cancellationToken);

        return await Save(cancellationToken);
    }

    // The row version and unique indexes stop two people acting at the same time
    private async Task<IActionResult> Save(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Someone else just acted on this document. Reload the page." });
        }
    }

    private Task<Document?> Find(Guid id, CancellationToken cancellationToken) =>
        db.Documents
            .VisibleTo(User)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    private IActionResult Invalid(string message) => BadRequest(new { message });

    private IActionResult Missing() => NotFound(new { message = "Document not found." });
}