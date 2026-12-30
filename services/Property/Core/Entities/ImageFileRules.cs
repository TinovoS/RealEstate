using Property.Core.Enums;

namespace Property.Core.Entities;

/// <summary>
/// Which files are accepted as property images. The type is read from the first bytes of the file
/// (its "magic number"), never from the file name or the Content-Type the browser sends, so a renamed
/// <c>.exe</c> is not accepted as a <c>.jpg</c>.
/// </summary>
public static class ImageFileRules
{
    /// <summary>Largest file: 5 MB.</summary>
    public const long MaxSizeBytes = 5 * 1024 * 1024;

    /// <summary>Most images per property.</summary>
    public const int MaxImagesPerProperty = 10;

    /// <summary>How many first bytes <see cref="DetectType"/> needs.</summary>
    public const int HeaderLength = 8;

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>The image type from the file's first bytes, or <c>null</c> when it is neither JPEG nor PNG.</summary>
    public static ImageFileType? DetectType(ReadOnlySpan<byte> header) =>
        header.StartsWith(PngSignature) ? ImageFileType.Png
        : header.StartsWith(JpegSignature) ? ImageFileType.Jpeg
        : null;

    /// <summary>The MIME type sent with the image.</summary>
    public static string ContentType(ImageFileType type) => type switch
    {
        ImageFileType.Jpeg => "image/jpeg",
        ImageFileType.Png => "image/png",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    /// <summary>The file extension, without the dot.</summary>
    public static string Extension(ImageFileType type) => type switch
    {
        ImageFileType.Jpeg => "jpg",
        ImageFileType.Png => "png",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
