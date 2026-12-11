using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Manager,Finance,Viewer")]
public class ReportsController(ReportService reports) : ControllerBase
{
    private const string ExcelType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] ReportFilter filter, CancellationToken cancellationToken)
    {
        if (Check(filter) is { } message) return BadRequest(new { message });

        return Ok(await reports.BuildAsync(filter, cancellationToken));
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> Pdf(
        [FromQuery] ReportFilter filter, CancellationToken cancellationToken)
    {
        if (Check(filter) is { } message) return BadRequest(new { message });

        var report = await reports.BuildAsync(filter, cancellationToken);

        return File(ReportExporter.ToPdf(report), "application/pdf", "report.pdf");
    }

    [HttpGet("excel")]
    public async Task<IActionResult> Excel(
        [FromQuery] ReportFilter filter, CancellationToken cancellationToken)
    {
        if (Check(filter) is { } message) return BadRequest(new { message });

        var report = await reports.BuildAsync(filter, cancellationToken);

        return File(ReportExporter.ToExcel(report), ExcelType, "report.xlsx");
    }

    private static string? Check(ReportFilter filter)
    {
        if (filter.From > filter.To) return "The 'from' date is after the 'to' date.";
        if (filter.Min > filter.Max) return "The minimum amount is more than the maximum.";

        return null;
    }
}