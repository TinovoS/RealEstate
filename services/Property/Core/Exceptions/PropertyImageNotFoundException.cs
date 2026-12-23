namespace Property.Core.Exceptions;

/// <summary>The property has no image with this id (404).</summary>
public sealed class PropertyImageNotFoundException(Guid imageId)
    : Exception($"Image {imageId} was not found.")
{
    /// <summary>The id that was asked for.</summary>
    public Guid ImageId { get; } = imageId;
}
