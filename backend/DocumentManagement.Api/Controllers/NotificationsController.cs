using DocumentManagement.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController(ApplicationDbContext db) : ControllerBase
{
    private string UserId => User.FindFirst("sub")!.Value;

    // Everyone sees only their own notifications
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = UserId;
        var mine = db.Notifications.Where(n => n.UserId == userId);

        return Ok(new
        {
            unread = await mine.CountAsync(n => !n.IsRead, cancellationToken),
            items = await mine
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .Select(n => new { n.Id, n.DocumentId, n.Message, n.IsRead, n.CreatedAt })
                .ToListAsync(cancellationToken)
        });
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken cancellationToken)
    {
        var userId = UserId;

        await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), cancellationToken);

        return NoContent();
    }
}