using Microsoft.Extensions.Logging;
using Property.App.DTOs;
using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;

namespace Property.App.Services;

/// <inheritdoc />
public sealed class PropertyImageService(
    IPropertyRepository properties,
    IImageStorage storage,
    TimeProvider clock,
    ILogger<PropertyImageService> logger) : IPropertyImageService
{
    /// <inheritdoc />
    public async Task<PropertyImageResponse> UploadAsync(Guid userId, Guid propertyId, ImageFile file, CancellationToken cancellationToken)
    {
        var property = await properties.GetManagedAsync(userId, propertyId, cancellationToken);
        property.EnsureCanBeEditedBy(userId, "change the images");

        // Read at most one byte more than allowed, so a too large file is caught without reading all of it.
        using var buffer = new MemoryStream();
        await CopyAtMostAsync(file.Content, buffer, ImageFileRules.MaxSizeBytes + 1, cancellationToken);

        var type = ImageFileRules.DetectType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, ImageFileRules.HeaderLength)))
            ?? throw new BusinessRuleViolationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"'{file.FileName}' is not a JPEG or PNG image."],
            });

        // The domain checks the status, the number of images and the size.
        var image = property.AddImage(type, buffer.Length, clock.GetUtcNow());

        // The file first, then the database; if the database fails, remove the file again.
        buffer.Position = 0;
        await storage.SaveAsync(image.StorageKey, buffer, cancellationToken);
        try
        {
            await properties.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DeleteFileAsync(image.StorageKey);
            throw;
        }

        return PropertyImageResponse.From(image);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid userId, Guid propertyId, Guid imageId, CancellationToken cancellationToken)
    {
        var property = await properties.GetManagedAsync(userId, propertyId, cancellationToken);
        property.EnsureCanBeEditedBy(userId, "change the images");

        var removed = property.RemoveImage(imageId, clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        await DeleteFileAsync(removed.StorageKey);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PropertyImageResponse>> SetCoverAsync(
        Guid userId, Guid propertyId, Guid imageId, CancellationToken cancellationToken)
    {
        var property = await properties.GetManagedAsync(userId, propertyId, cancellationToken);
        property.EnsureCanBeEditedBy(userId, "change the images");

        property.SetCoverImage(imageId, clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        return PropertyImageResponse.ListFrom(property);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PropertyImageResponse>> ReorderAsync(
        Guid userId, Guid propertyId, ReorderImagesRequest request, CancellationToken cancellationToken)
    {
        var property = await properties.GetManagedAsync(userId, propertyId, cancellationToken);
        property.EnsureCanBeEditedBy(userId, "change the images");

        property.ReorderImages(request.ImageIds, clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        return PropertyImageResponse.ListFrom(property);
    }

    /// <inheritdoc />
    public async Task<(Stream Content, string ContentType)> OpenAsync(
        Guid propertyId, Guid imageId, Guid? userId, bool isBroker, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        // A property the user may not see answers exactly like one that does not exist.
        if (property is null || !property.CanBeViewedBy(userId, isBroker))
        {
            throw new PropertyNotFoundException(propertyId);
        }

        var image = property.Images.FirstOrDefault(i => i.Id == imageId) ?? throw new PropertyImageNotFoundException(imageId);
        var content = await storage.OpenReadAsync(image.StorageKey, cancellationToken);

        if (content is null)
        {
            logger.LogError("Image {ImageId} of property {PropertyId} is in the database but its file is missing.", imageId, propertyId);
            throw new PropertyImageNotFoundException(imageId);
        }

        return (content, image.ContentType);
    }

    // A file left on disk is only wasted space; it must not turn a successful request into an error.
    private async Task DeleteFileAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not delete image file {StorageKey}.", key);
        }
    }

    private static async Task CopyAtMostAsync(Stream source, Stream destination, long maxBytes, CancellationToken cancellationToken)
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;

        while (total < maxBytes
            && (read = await source.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, maxBytes - total)), cancellationToken)) > 0)
        {
            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            total += read;
        }
    }
}
