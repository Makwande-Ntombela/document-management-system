using System.Runtime.InteropServices;
using DocumentManagement.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace DocumentManagement.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class HealthController(
    ApplicationDbContext db,
    ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "Healthy",
        service = "DocumentManagement.Api",
        framework = RuntimeInformation.FrameworkDescription,
        timeUtc = DateTime.UtcNow
    });

    [HttpGet("database")]
    public async Task<IActionResult> Database(CancellationToken cancellationToken)
    {
        try
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            await db.Database.CloseConnectionAsync();

            return Ok(new { status = "Healthy", database = "Connected" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database connection failed");

            return StatusCode(503, new { status = "Unhealthy", database = "Unreachable" });
        }
    }
}