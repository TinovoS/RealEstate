using System.ComponentModel.DataAnnotations;

namespace Property.Infrastructure.Images;

/// <summary>Where image files are kept, from the <c>ImageStorage</c> section.</summary>
public sealed class ImageStorageOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "ImageStorage";

    /// <summary>The folder for the image files; relative paths start in the service's working folder. Docker: a volume.</summary>
    [Required]
    public string RootPath { get; set; } = "data/images";
}
