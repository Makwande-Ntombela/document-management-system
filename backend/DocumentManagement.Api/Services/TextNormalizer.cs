namespace DocumentManagement.Api.Services;

public static class TextNormalizer
{
    // "inv 2026-001" and "INV2026001" both become "INV2026001"
    public static string Normalize(string value) =>
        new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
}
