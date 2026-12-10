using DocumentManagement.Api.Data;
using DocumentManagement.Api.Models.Enums;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var userId = User.FindFirst("sub")!.Value;
        var visible = db.Documents.VisibleTo(User);
        var submitted = visible.Where(d => d.SubmissionNumber > 0);
        var stage = DocumentAccess.ApprovalStageFor(User);

        var awaitingMyApproval = stage == ApprovalStage.None
            ? 0
            : await db.Documents.CountAsync(d =>
                d.Status == DocumentStatus.Pending &&
                d.CurrentApprovalStage == stage &&
                !d.ApprovalActions.Any(a =>
                    a.UserId == userId &&
                    a.Action == ApprovalDecision.Approved &&
                    a.ApprovalStage != stage));

        return Ok(new
        {
            pending = await submitted.CountAsync(d => d.Status == DocumentStatus.Pending),
            approved = await submitted.CountAsync(d => d.Status == DocumentStatus.Approved),
            rejected = await submitted.CountAsync(d => d.Status == DocumentStatus.Rejected),
            drafts = await visible.CountAsync(d => d.SubmissionNumber == 0),
            needsMyCorrection = await db.Documents.CountAsync(d =>
                d.UploadedByUserId == userId && d.Status == DocumentStatus.Rejected),
            awaitingMyApproval
        });
    }
}