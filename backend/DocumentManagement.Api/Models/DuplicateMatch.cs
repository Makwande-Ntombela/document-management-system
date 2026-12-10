using DocumentManagement.Api.Models.Enums;

namespace DocumentManagement.Api.Models;

public class DuplicateMatch
{
    public long Id { get; set; }

    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = null!;

    public Guid MatchedDocumentId { get; set; }
    public Document MatchedDocument { get; set; } = null!;

    public DuplicateMatchType MatchType { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}
