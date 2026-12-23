using Property.Core.Enums;

namespace Property.Core.Entities;

/// <summary>
/// One image of a property. The file itself is on disk (<see cref="Interfaces.IImageStorage"/>) under <see cref="StorageKey"/>;
/// only this description is in the database. Created and changed only through <see cref="RealEstateProperty"/>.
/// </summary>
public sealed class PropertyImage
{
    // For EF Core.
    private PropertyImage()
    {
    }

    internal PropertyImage(Guid propertyId, ImageFileType fileType, long sizeBytes, int sortOrder, bool isCover, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        PropertyId = propertyId;
        FileType = fileType;
        SizeBytes = sizeBytes;
        SortOrder = sortOrder;
        IsCover = isCover;
        UploadedAt = now;
    }

    /// <summary>Id.</summary>
    public Guid Id { get; private set; }

    /// <summary>The property it belongs to.</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>JPEG or PNG, read from the file's content.</summary>
    public ImageFileType FileType { get; private set; }

    /// <summary>File size in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Position in the gallery, from 0.</summary>
    public int SortOrder { get; internal set; }

    /// <summary>The cover image shown on the listing card; exactly one per property that has images.</summary>
    public bool IsCover { get; internal set; }

    /// <summary>When it was uploaded (UTC).</summary>
    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>Where the file is kept: <c>{propertyId}/{imageId}.{jpg|png}</c>.</summary>
    public string StorageKey => $"{PropertyId}/{Id}.{ImageFileRules.Extension(FileType)}";

    /// <summary>The MIME type of the file.</summary>
    public string ContentType => ImageFileRules.ContentType(FileType);
}
