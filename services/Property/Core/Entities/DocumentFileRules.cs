using Property.Core.Enums;

namespace Property.Core.Entities;

/// <summary>
/// Which files are accepted as documents. Like images, the type is read from the first bytes of the file,
/// never from the file name or the Content-Type the browser sends.
/// </summary>
public static class DocumentFileRules
{
    /// <summary>Largest file: 5 MB.</summary>
    public const long MaxSizeBytes = 5 * 1024 * 1024;

    /// <summary>How many first bytes <see cref="DetectType"/> needs.</summary>
    public const int HeaderLength = 8;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    /// <summary>The document type from the file's first bytes, or <c>null</c> when it is not a PDF, JPEG or PNG.</summary>
    public static DocumentFileType? DetectType(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(PdfSignature))
        {
            return DocumentFileType.Pdf;
        }

        return ImageFileRules.DetectType(header) switch
        {
            ImageFileType.Jpeg => DocumentFileType.Jpeg,
            ImageFileType.Png => DocumentFileType.Png,
            _ => null,
        };
    }

    /// <summary>The MIME type sent with the document.</summary>
    public static string ContentType(DocumentFileType type) => type switch
    {
        DocumentFileType.Pdf => "application/pdf",
        DocumentFileType.Jpeg => "image/jpeg",
        DocumentFileType.Png => "image/png",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    /// <summary>The file extension, without the dot.</summary>
    public static string Extension(DocumentFileType type) => type switch
    {
        DocumentFileType.Pdf => "pdf",
        DocumentFileType.Jpeg => "jpg",
        DocumentFileType.Png => "png",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
