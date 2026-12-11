using DocumentManagement.Api.Data;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Services;

public class ReportService(ApplicationDbContext db)
{
    public async Task<ReportDto> BuildAsync(ReportFilter filter, CancellationToken cancellationToken)
    {
        var documents = await Load(filter, cancellationToken);

        // Rejected documents are not spend, unless someone asks for them by status
        var spend = filter.Status is null
            ? documents.Where(d => d.Status != DocumentStatus.Rejected).ToList()
            : documents;

        return new ReportDto(Describe(filter),
        [
            Summary(spend),
            ByMonth(spend),
            Vendors(spend),
            ApprovalStatus(documents),
            Vat(spend),
            AnomalyChecks.Build(spend),
            Detail(documents)
        ]);
    }

    private async Task<List<Document>> Load(ReportFilter filter, CancellationToken cancellationToken)
    {
        // Drafts are never reported, so every role sees the same figures
        var query = db.Documents.AsNoTracking().Where(d => d.SubmissionNumber > 0);

        if (filter.From is { } from) query = query.Where(d => d.DocumentDate >= from);
        if (filter.To is { } to) query = query.Where(d => d.DocumentDate <= to);
        if (filter.Status is { } status) query = query.Where(d => d.Status == status);
        if (filter.Min is { } min) query = query.Where(d => Math.Abs(d.TotalAmount ?? 0) >= min);
        if (filter.Max is { } max) query = query.Where(d => Math.Abs(d.TotalAmount ?? 0) <= max);

        if (!string.IsNullOrWhiteSpace(filter.Vendor))
        {
            var vendor = TextNormalizer.Normalize(filter.Vendor);
            query = query.Where(d => d.NormalizedVendorName!.Contains(vendor));
        }

        return await query.OrderBy(d => d.DocumentDate).ToListAsync(cancellationToken);
    }

    // All money goes through FinancialCalculator so credit notes are negative
    private static decimal Total(Document d) =>
        FinancialCalculator.Signed(d.DocumentType, d.TotalAmount) ?? 0;

    private static decimal VatOf(Document d) =>
        FinancialCalculator.Signed(d.DocumentType, d.VatAmount) ?? 0;

    private static decimal SubtotalOf(Document d) =>
        FinancialCalculator.Signed(d.DocumentType, d.Subtotal) ?? 0;

    private static string Month(Document d) => d.DocumentDate?.ToString("yyyy-MM") ?? "Unknown";

    private static int Count(IEnumerable<Document> documents, DocumentType type) =>
        documents.Count(d => d.DocumentType == type);

    private static ReportSection Summary(List<Document> documents)
    {
        var invoices = documents.Where(d => d.DocumentType == DocumentType.Invoice).ToList();
        var credits = documents.Where(d => d.DocumentType == DocumentType.CreditNote).ToList();

        return new("Spend summary", ["Type", "Documents", "Total (R)"],
        [
            ["Invoices", invoices.Count, invoices.Sum(Total)],
            ["Credit notes", credits.Count, credits.Sum(Total)],
            ["Net spend", documents.Count, documents.Sum(Total)]
        ]);
    }

    private static ReportSection ByMonth(List<Document> documents) =>
        new("Spend by month", ["Month", "Documents", "Net spend (R)"],
            documents.GroupBy(Month)
                .OrderBy(g => g.Key)
                .Select(g => new object[] { g.Key, g.Count(), g.Sum(Total) })
                .ToList());

    private static ReportSection Vendors(List<Document> documents) =>
        new("Vendor analysis", ["Vendor", "Invoices", "Credit notes", "Net spend (R)"],
            documents.GroupBy(d => d.NormalizedVendorName ?? "")
                .OrderByDescending(g => g.Sum(Total))
                .Select(g => new object[]
                {
                    g.First().VendorName ?? "Unknown",
                    Count(g, DocumentType.Invoice),
                    Count(g, DocumentType.CreditNote),
                    g.Sum(Total)
                })
                .ToList());

    private static ReportSection ApprovalStatus(List<Document> documents) =>
        new("Approval status", ["Status", "Waiting at", "Documents", "Net value (R)"],
            documents.GroupBy(d => new { d.Status, d.CurrentApprovalStage })
                .OrderBy(g => g.Key.Status).ThenBy(g => g.Key.CurrentApprovalStage)
                .Select(g => new object[]
                {
                    g.Key.Status.ToString(),
                    g.Key.CurrentApprovalStage == ApprovalStage.None
                        ? "-" : g.Key.CurrentApprovalStage.ToString(),
                    g.Count(),
                    g.Sum(Total)
                })
                .ToList());

    private static ReportSection Vat(List<Document> documents)
    {
        var rows = documents.GroupBy(Month)
            .OrderBy(g => g.Key)
            .Select(g => new object[] { g.Key, g.Sum(SubtotalOf), g.Sum(VatOf), g.Sum(Total) })
            .ToList();

        rows.Add(["All months", documents.Sum(SubtotalOf), documents.Sum(VatOf), documents.Sum(Total)]);

        return new("VAT", ["Month", "Subtotal (R)", "VAT (R)", "Total (R)"], rows);
    }

    private static ReportSection Detail(List<Document> documents) =>
        new("Documents", ["Date", "Vendor", "Number", "Type", "Status", "VAT (R)", "Total (R)"],
            documents.Select(d => new object[]
            {
                d.DocumentDate?.ToString("yyyy-MM-dd") ?? "-",
                d.VendorName ?? "-",
                d.InvoiceNumber ?? "-",
                d.DocumentType == DocumentType.CreditNote ? "Credit note" : "Invoice",
                d.Status.ToString(),
                VatOf(d),
                Total(d)
            }).ToList());

    private static string Describe(ReportFilter f)
    {
        var parts = new List<string>
        {
            $"Dates: {f.From?.ToString("yyyy-MM-dd") ?? "any"} to {f.To?.ToString("yyyy-MM-dd") ?? "any"}",
            $"Status: {f.Status?.ToString() ?? "all (spend and VAT exclude rejected)"}"
        };

        if (!string.IsNullOrWhiteSpace(f.Vendor)) parts.Add($"Vendor: {f.Vendor.Trim()}");
        if (f.Min is not null) parts.Add($"Minimum: R{f.Min}");
        if (f.Max is not null) parts.Add($"Maximum: R{f.Max}");

        return string.Join(" | ", parts);
    }
}