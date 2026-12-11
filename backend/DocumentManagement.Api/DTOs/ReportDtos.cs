using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.DTOs;

public class ReportFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Vendor { get; set; }
    public DocumentStatus? Status { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
}

// Columns ending in "(R)" hold money
public record ReportSection(string Title, string[] Columns, List<object[]> Rows);

public record ReportDto(string Description, List<ReportSection> Sections);