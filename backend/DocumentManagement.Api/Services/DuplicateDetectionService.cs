using DocumentManagement.Api.Data;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Services;

public record DuplicateFound(Document Other, DuplicateMatchType Type);

public class DuplicateDetectionService(ApplicationDbContext db)
{
    // Looks at every document, including other users' drafts
    public async Task<List<DuplicateFound>> FindAsync(
        Document document, CancellationToken cancellationToken)
    {
        var id = document.Id;
        var hash = document.FileHash;
        var type = document.DocumentType;
        var vendor = document.NormalizedVendorName;
        var number = document.NormalizedInvoiceNumber;
        var total = document.TotalAmount;

        var others = await db.Documents
            .AsNoTracking()
            .Where(o => o.Id != id &&
                (o.FileHash == hash ||
                 (vendor != null && o.NormalizedVendorName == vendor &&
                    ((number != null && o.NormalizedInvoiceNumber == number) ||
                     (total != null && o.TotalAmount == total && o.DocumentType == type)))))
            .OrderBy(o => o.UploadedAt)
            .ToListAsync(cancellationToken);

        return others.Select(o => new DuplicateFound(o, Strongest(document, o))).ToList();
    }

    // Replaces the stored matches for this document
    public async Task SaveAsync(Document document, CancellationToken cancellationToken)
    {
        var found = await FindAsync(document, cancellationToken);

        db.DuplicateMatches.RemoveRange(db.DuplicateMatches
            .Where(m => m.DocumentId == document.Id || m.MatchedDocumentId == document.Id));

        foreach (var (other, matchType) in found)
        {
            // DocumentId is always the newer copy, MatchedDocumentId the earlier one
            var isNewer = document.UploadedAt >= other.UploadedAt;

            db.DuplicateMatches.Add(new DuplicateMatch
            {
                DocumentId = isNewer ? document.Id : other.Id,
                MatchedDocumentId = isNewer ? other.Id : document.Id,
                MatchType = matchType
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static DuplicateMatchType Strongest(Document document, Document other)
    {
        if (other.FileHash == document.FileHash)
            return DuplicateMatchType.FileHash;

        if (document.NormalizedInvoiceNumber != null &&
            other.NormalizedInvoiceNumber == document.NormalizedInvoiceNumber)
            return DuplicateMatchType.InvoiceNumber;

        return DuplicateMatchType.VendorAmount;
    }
}