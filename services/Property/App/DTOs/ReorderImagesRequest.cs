namespace Property.App.DTOs;

/// <summary>The new gallery order: every image id of the property, each exactly once.</summary>
public sealed class ReorderImagesRequest
{
    public IReadOnlyList<Guid> ImageIds { get; init; } = [];
}
