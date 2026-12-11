using System.Globalization;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Services;

// Trends and anomalies are worked out here in C#. The AI only explains them.
public static class AnomalyChecks
{
    private const decimal VatRate = 0.15m;

    public static ReportSection Build(List<Document> documents)
    {
        var invoices = documents.Where(d => d.DocumentType == DocumentType.Invoice).ToList();
        var invoiced = invoices.Sum(Amount);

        return new("Trends and anomalies", ["Check", "Result"],
        [
            ["Monthly trend", Trend(documents)],
            ["Largest invoice", Largest(invoices, invoiced)],
            ["Biggest vendor", TopVendor(invoices, invoiced)],
            ["Credited back", Credited(documents, invoiced)],
            ["Invoices over twice the median", Unusual(invoices)],
            ["VAT is not 15% (may be zero-rated)", OddVat(documents)]
        ]);
    }

    private static decimal Amount(Document d) => Math.Abs(d.TotalAmount ?? 0);

    private static string Money(decimal value) =>
        "R " + value.ToString("N2", CultureInfo.InvariantCulture);

    private static string Percent(decimal part, decimal whole) =>
        (part / whole * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Name(Document d) =>
        $"{d.VendorName} {d.InvoiceNumber} ({Money(Amount(d))})";

    private static string Trend(List<Document> documents)
    {
        var months = documents
            .Where(d => d.DocumentDate is not null)
            .GroupBy(d => d.DocumentDate!.Value.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                Month = g.Key,
                Net = g.Sum(d => FinancialCalculator.Signed(d.DocumentType, d.TotalAmount) ?? 0)
            })
            .ToList();

        if (months.Count < 2) return "Fewer than two months of data, so there is no trend yet";

        var previous = months[^2];
        var latest = months[^1];
        var text = $"{previous.Month}: {Money(previous.Net)}, {latest.Month}: {Money(latest.Net)}";

        if (previous.Net <= 0) return text;

        var change = latest.Net - previous.Net;

        return $"{text} ({(change >= 0 ? "up" : "down")} {Percent(Math.Abs(change), previous.Net)})";
    }

    private static string Largest(List<Document> invoices, decimal invoiced)
    {
        if (invoiced == 0) return "No invoices";

        var largest = invoices.MaxBy(Amount)!;

        return $"{Name(largest)}, {Percent(Amount(largest), invoiced)} of the invoiced amount";
    }

    private static string TopVendor(List<Document> invoices, decimal invoiced)
    {
        if (invoiced == 0) return "No invoices";

        var top = invoices
            .GroupBy(d => d.NormalizedVendorName)
            .OrderByDescending(g => g.Sum(Amount))
            .First();

        return $"{top.First().VendorName}: {Percent(top.Sum(Amount), invoiced)} of the invoiced amount";
    }

    private static string Credited(List<Document> documents, decimal invoiced)
    {
        if (invoiced == 0) return "No invoices";

        var credited = documents.Where(d => d.DocumentType == DocumentType.CreditNote).Sum(Amount);

        return $"{Money(credited)}, {Percent(credited, invoiced)} of the invoiced amount";
    }

    private static string Unusual(List<Document> invoices)
    {
        if (invoices.Count < 3) return "Needs at least three invoices";

        var sorted = invoices.Select(Amount).Order().ToList();
        var middle = sorted.Count / 2;
        var median = sorted.Count % 2 == 1
            ? sorted[middle]
            : (sorted[middle - 1] + sorted[middle]) / 2;

        return Join(invoices.Where(d => Amount(d) > median * 2));
    }

    private static string OddVat(List<Document> documents) =>
        Join(documents.Where(d =>
            d.Subtotal is not null &&
            Math.Abs(Math.Abs(d.VatAmount ?? 0) - Math.Abs(d.Subtotal.Value) * VatRate) > 1));

    private static string Join(IEnumerable<Document> found)
    {
        var all = found.ToList();

        if (all.Count == 0) return "None found";

        var text = string.Join("; ", all.Take(5).Select(Name));

        return all.Count > 5 ? $"{text}; and {all.Count - 5} more" : text;
    }
}