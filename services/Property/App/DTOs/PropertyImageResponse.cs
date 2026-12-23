using Property.Core.Entities;

namespace Property.App.DTOs;

/// <summary>One image of a property.</summary>
public sealed class PropertyImageResponse
{
    public required Guid Id { get; init; }

    /// <summary>Where the file is, relative to the API base (the gateway): <c>/properties/{propertyId}/images/{imageId}</c>.</summary>
    public required string Url { get; init; }

    /// <summary>Position in the gallery, from 0.</summary>
    public required int SortOrder { get; init; }

    /// <summary>The cover image of the listing.</summary>
    public required bool IsCover { get; init; }

    /// <summary><c>image/jpeg</c> or <c>image/png</c>.</summary>
    public required string ContentType { get; init; }

    public required long SizeBytes { get; init; }

    /// <summary>The address under which <c>GET</c> returns the file.</summary>
    public static string UrlFor(Guid propertyId, Guid imageId) => $"/properties/{propertyId}/images/{imageId}";

    public static PropertyImageResponse From(PropertyImage image) => new()
    {
        Id = image.Id,
        Url = UrlFor(image.PropertyId, image.Id),
        SortOrder = image.SortOrder,
        IsCover = image.IsCover,
        ContentType = image.ContentType,
        SizeBytes = image.SizeBytes,
    };

    /// <summary>All images of a property, in gallery order.</summary>
    public static IReadOnlyList<PropertyImageResponse> ListFrom(RealEstateProperty property) =>
        property.Images.Select(From).ToList();
}
