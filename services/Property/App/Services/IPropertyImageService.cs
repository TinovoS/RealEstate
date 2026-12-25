using Property.App.DTOs;

namespace Property.App.Services;

/// <summary>The images of a property: the seller manages them while Draft, the representing broker while Represented (PR-6); who may see them follows the status.</summary>
public interface IPropertyImageService
{
    /// <summary>Adds an image (JPEG or PNG, at most 5 MB) at the end of the gallery.</summary>
    Task<PropertyImageResponse> UploadAsync(Guid userId, Guid propertyId, ImageFile file, CancellationToken cancellationToken);

    /// <summary>Deletes an image and its file.</summary>
    Task DeleteAsync(Guid userId, Guid propertyId, Guid imageId, CancellationToken cancellationToken);

    /// <summary>Makes an image the cover; returns the gallery.</summary>
    Task<IReadOnlyList<PropertyImageResponse>> SetCoverAsync(Guid userId, Guid propertyId, Guid imageId, CancellationToken cancellationToken);

    /// <summary>Puts the images in a new order; returns the gallery.</summary>
    Task<IReadOnlyList<PropertyImageResponse>> ReorderAsync(
        Guid userId, Guid propertyId, ReorderImagesRequest request, CancellationToken cancellationToken);

    /// <summary>The file of an image, if this user may see the property.</summary>
    /// <param name="propertyId">The property.</param>
    /// <param name="imageId">The image.</param>
    /// <param name="userId">The signed-in user, or <c>null</c> for a guest.</param>
    /// <param name="isBroker">Whether the user is a broker.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<(Stream Content, string ContentType)> OpenAsync(
        Guid propertyId, Guid imageId, Guid? userId, bool isBroker, CancellationToken cancellationToken);
}
