namespace DocumentManagement.Api.Services;

public static class TextNormalizer
{
    // "inv 2026-001" and "INV2026001" both become "INV2026001"
    public static string Normalize(string value) =>
        new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    public static string? NormalizeOrNull(string? value)
    {
        var result = Normalize(value ?? string.Empty);

        return result.Length == 0 ? null : result;
    }
}