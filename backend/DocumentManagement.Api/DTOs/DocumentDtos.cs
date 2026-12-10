using System.ComponentModel.DataAnnotations;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Services;

namespace DocumentManagement.Api.DTOs;

public record DocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    string DocumentType,
    string Status,
    string ProcessingStatus,
    string CurrentApprovalStage,
    int SubmissionNumber,
    string UploadedBy,
    DateTime UploadedAt,
    string? VendorName,
    string? InvoiceNumber,
    DateOnly? DocumentDate,
    decimal? Subtotal,
    decimal? VatAmount,
    decimal? TotalAmount,
    decimal? SignedTotal)
{
    public bool IsPossibleDuplicate { get; init; }

    public static DocumentDto From(Document d) => new(
        d.Id,
        d.FileName,
        d.ContentType,
        d.DocumentType.ToString(),
        d.Status.ToString(),
        d.ProcessingStatus.ToString(),
        d.CurrentApprovalStage.ToString(),
        d.SubmissionNumber,
        d.UploadedBy.FullName,
        d.UploadedAt,
        d.VendorName,
        d.InvoiceNumber,
        d.DocumentDate,
        d.Subtotal,
        d.VatAmount,
        d.TotalAmount,
        FinancialCalculator.Signed(d.DocumentType, d.TotalAmount));
}

public record DuplicateWarning(Guid? DocumentId, string Message);

public record UpdateDocumentRequest(
    [Required] string DocumentType,
    [Required, StringLength(200)] string VendorName,
    [Required, StringLength(100)] string InvoiceNumber,
    [Required] DateOnly? DocumentDate,
    [Required] decimal? Subtotal,
    [Required] decimal? VatAmount,
    [Required] decimal? TotalAmount);