using System.ComponentModel.DataAnnotations;

namespace Property.Infrastructure.Microsoft.Azure.BlobStorage;

/// <summary>Azure Storage account with the uploaded files, from the <c>BlobStorage</c> section.</summary>
public sealed class BlobStorageOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "BlobStorage";

    /// <summary>Secret connection string of the storage account. It has no default.</summary>
    [Required]
    public string? ConnectionString { get; init; }
}
