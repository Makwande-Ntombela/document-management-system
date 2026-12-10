namespace DocumentManagement.Api.Services;

public static class FileSignature
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] TiffLittleEndian = [0x49, 0x49, 0x2A, 0x00];
    private static readonly byte[] TiffBigEndian = [0x4D, 0x4D, 0x00, 0x2A];

    public static (string ContentType, string[] Extensions)? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith("%PDF-"u8))
            return ("application/pdf", [".pdf"]);

        if (bytes.StartsWith(Png))
            return ("image/png", [".png"]);

        if (bytes.StartsWith(Jpeg))
            return ("image/jpeg", [".jpg", ".jpeg"]);

        if (bytes.StartsWith(TiffLittleEndian) || bytes.StartsWith(TiffBigEndian))
            return ("image/tiff", [".tif", ".tiff"]);

        return null;
    }
}
