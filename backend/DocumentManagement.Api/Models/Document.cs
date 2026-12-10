using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Models;

public class Document
{
    public Guid Id { get; set; }

    public string UploadedByUserId { get; set; } = string.Empty;
    public ApplicationUser UploadedBy { get; set; } = null!;

    public DocumentType DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;

    public string? VendorName { get; set; }
    public string? NormalizedVendorName { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? NormalizedInvoiceNumber { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public decimal? Subtotal { get; set; }
    public decimal? VatAmount { get; set; }
    public decimal? TotalAmount { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public ProcessingStatus ProcessingStatus { get; set; } = ProcessingStatus.Uploaded;
    public ApprovalStage CurrentApprovalStage { get; set; } = ApprovalStage.None;
    public int SubmissionNumber { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }

    public uint Version { get; set; }

    public List<ApprovalAction> ApprovalActions { get; set; } = [];
}
