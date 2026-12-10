namespace DocumentManagement.Api.Models;

public class ExtractionResult
{
    public long Id { get; set; }

    public Guid DocumentId { get; set; }
    public Document Document { get; set; } = null!;

    public string ModelName { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string? RawJson { get; set; }
    public string? ErrorMessage { get; set; }
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}