using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Mvc;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "Healthy",
        service = "DocumentManagement.Api",
        framework = RuntimeInformation.FrameworkDescription,
        timeUtc = DateTime.UtcNow
    });
}