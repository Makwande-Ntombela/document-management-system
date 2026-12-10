using DocumentManagement.Api.Data;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("{documentId:guid}")]
    public async Task<IActionResult> ForDocument(Guid documentId, CancellationToken cancellationToken)
    {
        // The history is only for people who may see the document
        var canSee = await db.Documents
            .VisibleTo(User)
            .AnyAsync(d => d.Id == documentId, cancellationToken);

        if (!canSee) return NotFound(new { message = "Document not found." });

        var entries = await (
            from log in db.AuditLogs
            where log.DocumentId == documentId
            join user in db.Users on log.UserId equals user.Id
            orderby log.CreatedAt, log.Id
            select new { log.Id, log.Action, log.Details, By = user.FullName, log.CreatedAt })
            .ToListAsync(cancellationToken);

        return Ok(entries);
    }
}