using System.Globalization;
using System.Security.Cryptography;
using DocumentManagement.Api.Data;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ApiException = Google.GenAI.ApiException;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController(
    ApplicationDbContext db,
    DocumentStorageService storage,
    DocumentExtractionService extraction,
    DuplicateDetectionService duplicates,
    IConfiguration configuration,
    ILogger<DocumentsController> logger) : ControllerBase
{
    private string UserId => User.FindFirst("sub")!.Value;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var documents = await db.Documents
            .VisibleTo(User)
            .Include(d => d.UploadedBy)
            .OrderByDescending(d => d.UploadedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var flagged = (await db.DuplicateMatches
            .Select(m => m.DocumentId)
            .ToListAsync(cancellationToken)).ToHashSet();

        return Ok(documents.Select(d =>
            DocumentDto.From(d) with { IsPossibleDuplicate = flagged.Contains(d.Id) }));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        var latest = await db.ExtractionResults
            .Where(x => x.DocumentId == id)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var warnings = new List<string>();

        if (latest is { IsSuccessful: false })
        {
            warnings.Add($"{latest.ErrorMessage} Click 'Read again with AI', or 'Correct details' to type them in.");
        }
        else if (latest?.RawJson is not null)
        {
            var kind = DocumentExtractionService.Parse(latest.RawJson).DocumentKind;

            if (!IsFinancial(kind))
            {
                warnings.Add("This document is neither an invoice nor a credit note.");
            }
            else if (kind == "credit_note" && document.DocumentType == DocumentType.Invoice)
            {
                warnings.Add("This looks like a credit note, but it is marked as an invoice. Click 'Correct details', change the type and save.");
            }
            else if (kind == "invoice" && document.DocumentType == DocumentType.CreditNote)
            {
                warnings.Add("This looks like an invoice, but it is marked as a credit note. Click 'Correct details', change the type and save.");
            }
        }

        if (warnings.Count == 0 && CanEdit(document) &&
            document.ProcessingStatus == ProcessingStatus.Extracted)
        {
            warnings.Add("Some details are missing or don't add up. Click 'Correct details' and save.");
        }

        return Ok(new
        {
            document = DocumentDto.From(document),
            canEdit = CanEdit(document),
            canDelete = CanDelete(document),
            warnings,
            duplicates = await DuplicateWarnings(document, cancellationToken)
        });
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();

        var bytes = await storage.DownloadAsync(document.StorageKey, cancellationToken);

        return File(bytes, document.ContentType, document.FileName);
    }

    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] DocumentType documentType,
        CancellationToken cancellationToken)
    {
        var maxMb = configuration.GetValue("Upload:MaxSizeMb", 10);

        if (!Enum.IsDefined(documentType))
            return Invalid("Choose Invoice or Credit note.");

        if (file is null || file.Length == 0)
            return Invalid("Choose a file that is not empty.");

        if (file.Length > maxMb * 1024 * 1024)
            return Invalid($"The file is larger than {maxMb} MB.");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var bytes = stream.ToArray();

        var signature = FileSignature.Detect(bytes);
        var fileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (signature is null || !signature.Value.Extensions.Contains(extension))
            return Invalid("Only real PDF, JPG, PNG and TIFF files are accepted.");

        if (fileName.Length > 260)
            return Invalid("The file name is too long.");

        // Checked before the AI is called, so a duplicate costs nothing
        var exact = await ExactDuplicateMessage(bytes, null, cancellationToken);
        if (exact is not null)
        {
            Audit("UploadRejected", null, $"Exact duplicate file: {fileName}");
            await db.SaveChangesAsync(cancellationToken);

            return Invalid(exact);
        }

        var id = Guid.NewGuid();
        var (fields, result) = await RunExtraction(
            id, bytes, signature.Value.ContentType, cancellationToken);

        if (fields is not null && !IsFinancial(fields.DocumentKind))
        {
            Audit("UploadRejected", null, $"Not an invoice or credit note: {fileName}");
            await db.SaveChangesAsync(cancellationToken);

            return Invalid("This document is neither an invoice nor a credit note, so it was not uploaded.");
        }

        var document = new Document
        {
            Id = id,
            UploadedByUserId = UserId,
            DocumentType = documentType,
            FileName = fileName,
            ContentType = signature.Value.ContentType,
            FileSizeBytes = bytes.Length,
            FileHash = Convert.ToHexString(SHA256.HashData(bytes)),
            StorageKey = $"{DateTime.UtcNow:yyyy/MM}/{id}{extension}"
        };

        Apply(document, fields);

        await storage.UploadAsync(
            document.StorageKey, bytes, document.ContentType, cancellationToken);

        try
        {
            db.Documents.Add(document);
            db.ExtractionResults.Add(result);
            Audit("DocumentUploaded", id, $"{documentType}: {fileName}");

            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Don't leave a file behind without a database record
            await storage.DeleteAsync(document.StorageKey);
            throw;
        }

        await duplicates.SaveAsync(document, cancellationToken);

        return Ok(new { id });
    }

    [HttpPost("{id:guid}/extract")]
    public async Task<IActionResult> RetryExtraction(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();
        if (!CanEdit(document)) return Forbid();

        var bytes = await storage.DownloadAsync(document.StorageKey, cancellationToken);
        var (fields, result) = await RunExtraction(
            id, bytes, document.ContentType, cancellationToken);

        db.ExtractionResults.Add(result);

        if (fields is not null && IsFinancial(fields.DocumentKind))
        {
            Apply(document, fields);
        }

        await db.SaveChangesAsync(cancellationToken);
        await duplicates.SaveAsync(document, cancellationToken);

        if (fields is null)
            return Invalid(result.ErrorMessage!);

        return IsFinancial(fields.DocumentKind)
            ? NoContent()
            : Invalid("This document is neither an invoice nor a credit note. Delete it and upload the correct file.");
    }

    // The uploader can swap the file while it is a draft or after a rejection
    [HttpPost("{id:guid}/file")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> ReplaceFile(
        Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();
        if (!CanEdit(document)) return Forbid();

        var maxMb = configuration.GetValue("Upload:MaxSizeMb", 10);

        if (file is null || file.Length == 0 || file.Length > maxMb * 1024 * 1024)
            return Invalid($"Choose a file up to {maxMb} MB that is not empty.");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var bytes = stream.ToArray();

        var signature = FileSignature.Detect(bytes);
        var fileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (signature is null || !signature.Value.Extensions.Contains(extension) || fileName.Length > 260)
            return Invalid("Only real PDF, JPG, PNG and TIFF files are accepted.");

        var exact = await ExactDuplicateMessage(bytes, id, cancellationToken);
        if (exact is not null) return Invalid(exact);

        var (fields, result) = await RunExtraction(
            id, bytes, signature.Value.ContentType, cancellationToken);

        if (fields is not null && !IsFinancial(fields.DocumentKind))
            return Invalid("That file is neither an invoice nor a credit note, so nothing was replaced.");

        var oldKey = document.StorageKey;

        document.FileName = fileName;
        document.ContentType = signature.Value.ContentType;
        document.FileSizeBytes = bytes.Length;
        document.FileHash = Convert.ToHexString(SHA256.HashData(bytes));
        document.StorageKey = $"{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid()}{extension}";

        // A complete new reading is ready to submit; otherwise it must be corrected
        Apply(document, fields);

        await storage.UploadAsync(
            document.StorageKey, bytes, document.ContentType, cancellationToken);

        try
        {
            db.ExtractionResults.Add(result);
            Audit("FileReplaced", id, $"{fileName}. Previous file kept as {oldKey}");
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(document.StorageKey);
            throw;
        }

        await duplicates.SaveAsync(document, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();
        if (!CanDelete(document)) return Invalid("Only the uploader or an Admin can delete, and only drafts.");

        db.ExtractionResults.RemoveRange(
            db.ExtractionResults.Where(x => x.DocumentId == id));
        db.DuplicateMatches.RemoveRange(
            db.DuplicateMatches.Where(m => m.DocumentId == id || m.MatchedDocumentId == id));
        db.Documents.Remove(document);
        Audit("DocumentDeleted", id, document.FileName);

        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await storage.DeleteAsync(document.StorageKey);
        }
        catch (Exception ex)
        {
            // The record is gone; a leftover file is only logged
            logger.LogError(ex, "Could not delete file {StorageKey}", document.StorageKey);
        }

        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id, UpdateDocumentRequest request, CancellationToken cancellationToken)
    {
        var document = await Find(id, cancellationToken);
        if (document is null) return Missing();
        if (!CanEdit(document)) return Forbid();

        if (!Enum.TryParse<DocumentType>(request.DocumentType, out var type) || !Enum.IsDefined(type))
            return Invalid("Choose Invoice or Credit note.");

        var subtotal = Math.Round(Math.Abs(request.Subtotal!.Value), 2);
        var vat = Math.Round(Math.Abs(request.VatAmount!.Value), 2);
        var total = Math.Round(Math.Abs(request.TotalAmount!.Value), 2);

        if (total == 0 || total >= 1_000_000_000_000m)
            return Invalid("Enter a realistic total above zero.");

        if (Math.Abs(subtotal + vat - total) > 0.02m)
            return Invalid("Subtotal plus VAT must equal the total.");

        var vendor = request.VendorName.Trim();
        var number = request.InvoiceNumber.Trim();

        if (TextNormalizer.Normalize(vendor).Length == 0 || TextNormalizer.Normalize(number).Length == 0)
            return Invalid("Vendor and document number need letters or numbers.");

        var before = Describe(document);

        document.DocumentType = type;
        document.VendorName = vendor;
        document.NormalizedVendorName = TextNormalizer.Normalize(vendor);
        document.InvoiceNumber = number;
        document.NormalizedInvoiceNumber = TextNormalizer.Normalize(number);
        document.DocumentDate = request.DocumentDate;
        document.Subtotal = subtotal;
        document.VatAmount = vat;
        document.TotalAmount = total;
        document.ProcessingStatus = ProcessingStatus.Confirmed;

        // Records what the AI value was and what the person changed it to
        Audit("DetailsCorrected", id, $"Was: {before}. Now: {Describe(document)}");
        await db.SaveChangesAsync(cancellationToken);
        await duplicates.SaveAsync(document, cancellationToken);

        return NoContent();
    }

    private Task<Document?> Find(Guid id, CancellationToken cancellationToken) =>
        db.Documents
            .VisibleTo(User)
            .Include(d => d.UploadedBy)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    // Other users' drafts are reported without revealing their details
    private async Task<List<DuplicateWarning>> DuplicateWarnings(
        Document document, CancellationToken cancellationToken)
    {
        var found = await duplicates.FindAsync(document, cancellationToken);
        var ids = found.Select(f => f.Other.Id).ToList();

        var visible = await db.Documents
            .VisibleTo(User)
            .Where(d => ids.Contains(d.Id))
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        return found.Select(f =>
        {
            var reason = f.Type switch
            {
                DuplicateMatchType.FileHash => "Exact duplicate: the same file as",
                DuplicateMatchType.InvoiceNumber => "Same vendor and document number as",
                _ => "Possible duplicate: same vendor and amount as"
            };

            return visible.Contains(f.Other.Id)
                ? new DuplicateWarning(f.Other.Id, $"{reason} {f.Other.FileName}.")
                : new DuplicateWarning(null, $"{reason} a draft uploaded by another user.");
        }).ToList();
    }

    // The same file cannot be added twice, whoever uploaded the first copy
    private async Task<string?> ExactDuplicateMessage(
        byte[] bytes, Guid? ignoreId, CancellationToken cancellationToken)
    {
        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        var other = await db.Documents
            .AsNoTracking()
            .Where(d => d.FileHash == hash && d.Id != ignoreId)
            .Select(d => new { d.Id, d.FileName, d.UploadedByUserId, d.SubmissionNumber })
            .FirstOrDefaultAsync(cancellationToken);

        if (other is null) return null;

        // Other users' drafts are not named
        var visible = other.SubmissionNumber > 0 ||
            other.UploadedByUserId == UserId || User.IsInRole(Roles.Admin);

        return visible
            ? $"This exact file has already been uploaded as {other.FileName}, so it was not added."
            : "This exact file has already been uploaded, so it was not added.";
    }

    private bool CanEdit(Document d) =>
        d.UploadedByUserId == UserId &&
        (d.SubmissionNumber == 0 || d.Status == DocumentStatus.Rejected);

    // Drafts only: submitted documents keep their approval history
    private bool CanDelete(Document d) =>
        d.SubmissionNumber == 0 &&
        (d.UploadedByUserId == UserId || User.IsInRole(Roles.Admin));

    private static bool IsFinancial(string? kind) => kind is "invoice" or "credit_note";

    private static string Reason(Exception ex) => ex switch
    {
        ApiException { StatusCode: 429 } => "The AI request limit was reached. Wait a minute.",
        ApiException { StatusCode: >= 500 } => "The AI service is busy. Try again shortly.",
        ApiException => "The AI rejected the request. Check the Gemini key and model name.",
        TimeoutException => "The AI took too long to respond.",
        _ => "The AI could not read this document."
    };

    private async Task<(ExtractedFields?, ExtractionResult)> RunExtraction(
        Guid documentId, byte[] bytes, string contentType, CancellationToken cancellationToken)
    {
        var result = new ExtractionResult
        {
            DocumentId = documentId,
            ModelName = extraction.ModelName
        };

        try
        {
            var outcome = await extraction.ExtractAsync(bytes, contentType, cancellationToken);

            result.IsSuccessful = true;
            result.ModelName = outcome.Model;
            result.RawJson = outcome.RawJson;
            result.InputTokens = outcome.InputTokens;
            result.OutputTokens = outcome.OutputTokens;

            return (outcome.Fields, result);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Extraction failed for document {DocumentId}", documentId);
            result.ErrorMessage = Reason(ex);

            return (null, result);
        }
    }

    private static void Apply(Document d, ExtractedFields? f)
    {
        if (f is null)
        {
            d.ProcessingStatus = ProcessingStatus.ExtractionFailed;
            return;
        }

        d.VendorName = Limit(f.VendorName, 200);
        d.InvoiceNumber = Limit(f.DocumentNumber, 100);
        d.NormalizedVendorName = TextNormalizer.NormalizeOrNull(d.VendorName);
        d.NormalizedInvoiceNumber = TextNormalizer.NormalizeOrNull(d.InvoiceNumber);
        d.DocumentDate = DateOnly.TryParseExact(
            f.DocumentDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date : null;
        d.Subtotal = Clean(f.Subtotal);
        d.VatAmount = Clean(f.VatAmount);
        d.TotalAmount = Clean(f.TotalAmount);

        // A complete reading can be submitted as it is
        d.ProcessingStatus = IsComplete(d, f.DocumentKind)
            ? ProcessingStatus.Confirmed
            : ProcessingStatus.Extracted;
    }

    private static bool IsComplete(Document d, string? kind) =>
        kind == (d.DocumentType == DocumentType.CreditNote ? "credit_note" : "invoice") &&
        d.NormalizedVendorName is not null &&
        d.NormalizedInvoiceNumber is not null &&
        d.DocumentDate is not null &&
        d.Subtotal is { } subtotal &&
        d.VatAmount is { } vat &&
        d.TotalAmount is { } total &&
        total > 0 &&
        Math.Abs(subtotal + vat - total) <= 0.02m;

    private static string Describe(Document d) =>
        $"{d.DocumentType}, {d.VendorName}, {d.InvoiceNumber}, {d.DocumentDate:yyyy-MM-dd}, " +
        $"{d.Subtotal} + {d.VatAmount} VAT = {d.TotalAmount}";

    private static string? Limit(string? value, int length) =>
        value is null || value.Length <= length ? value : value[..length];

    private static decimal? Clean(decimal? value) =>
        value is null || Math.Abs(value.Value) >= 1_000_000_000_000m
            ? null
            : Math.Round(Math.Abs(value.Value), 2);

    private void Audit(string action, Guid? documentId, string details) =>
        db.AuditLogs.Add(new AuditLog
        {
            UserId = UserId,
            DocumentId = documentId,
            Action = action,
            Details = Limit(details, 2000)
        });

    private IActionResult Invalid(string message) => BadRequest(new { message });

    private IActionResult Missing() => NotFound(new { message = "Document not found." });
}