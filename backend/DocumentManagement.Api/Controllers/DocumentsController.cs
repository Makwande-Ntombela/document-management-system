using System.Security.Cryptography;
using DocumentManagement.Api.Data;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController(
    ApplicationDbContext db,
    DocumentStorageService storage,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var documents = await db.Documents
            .VisibleTo(User)
            .Include(d => d.UploadedBy)
            .OrderByDescending(d => d.UploadedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(documents.Select(DocumentDto.From));
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken cancellationToken)
    {
        var document = await db.Documents
            .VisibleTo(User)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (document is null)
        {
            return NotFound(new { message = "Document not found." });
        }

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

        var id = Guid.NewGuid();
        var userId = User.FindFirst("sub")!.Value;

        var document = new Document
        {
            Id = id,
            UploadedByUserId = userId,
            DocumentType = documentType,
            FileName = fileName,
            ContentType = signature.Value.ContentType,
            FileSizeBytes = bytes.Length,
            FileHash = Convert.ToHexString(SHA256.HashData(bytes)),
            StorageKey = $"{DateTime.UtcNow:yyyy/MM}/{id}{extension}"
        };

        await storage.UploadAsync(
            document.StorageKey, bytes, document.ContentType, cancellationToken);

        try
        {
            db.Documents.Add(document);
            db.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                DocumentId = id,
                Action = "DocumentUploaded",
                Details = $"{documentType}: {fileName}"
            });

            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Don't leave a file behind without a database record
            await storage.DeleteAsync(document.StorageKey);
            throw;
        }

        return Ok(new { id });
    }

    private IActionResult Invalid(string message) => BadRequest(new { message });
}
