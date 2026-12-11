using System.Globalization;
using ClosedXML.Excel;
using DocumentManagement.Api.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DocumentManagement.Api.Services;

// Both exports print the same sections that the screen shows
public static class ReportExporter
{
    public static byte[] ToExcel(ReportDto report)
    {
        using var workbook = new XLWorkbook();

        foreach (var section in report.Sections)
        {
            var sheet = workbook.Worksheets.Add(section.Title);

            sheet.Cell(1, 1).Value = report.Description;

            for (var column = 0; column < section.Columns.Length; column++)
            {
                var header = sheet.Cell(3, column + 1);
                header.Value = section.Columns[column];
                header.Style.Font.Bold = true;
                sheet.Column(column + 1).Width = 20;

                if (section.Columns[column].EndsWith("(R)"))
                {
                    sheet.Column(column + 1).Style.NumberFormat.Format = "#,##0.00";
                }
            }

            for (var row = 0; row < section.Rows.Count; row++)
            {
                for (var column = 0; column < section.Columns.Length; column++)
                {
                    var value = section.Rows[row][column];

                    // Real numbers, so Excel can add them up
                    sheet.Cell(row + 4, column + 1).Value = value switch
                    {
                        decimal money => (XLCellValue)money,
                        int count => count,
                        _ => Convert.ToString(value) ?? ""
                    };
                }
            }
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    public static byte[] ToPdf(ReportDto report) =>
        QuestPDF.Fluent.Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.DefaultTextStyle(style => style.FontSize(9));

            page.Header().Column(header =>
            {
                header.Item().Text("Document Management Report").FontSize(16).Bold();
                header.Item().Text(report.Description);
            });

            page.Content().PaddingVertical(10).Column(content =>
            {
                content.Spacing(15);

                foreach (var section in report.Sections)
                {
                    content.Item().Column(block =>
                    {
                        block.Item().Text(section.Title).FontSize(12).Bold();
                        block.Item().Table(table => Fill(table, section));
                    });
                }
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();

    private static void Fill(TableDescriptor table, ReportSection section)
    {
        table.ColumnsDefinition(columns =>
        {
            foreach (var _ in section.Columns) columns.RelativeColumn();
        });

        table.Header(header =>
        {
            foreach (var name in section.Columns)
            {
                header.Cell().BorderBottom(1).Padding(3).Text(name).Bold();
            }
        });

        foreach (var row in section.Rows)
        {
            foreach (var value in row)
            {
                var text = value is decimal money
                    ? money.ToString("N2", CultureInfo.InvariantCulture)
                    : Convert.ToString(value) ?? "";

                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                    .Padding(3).Text(text);
            }
        }
    }
}