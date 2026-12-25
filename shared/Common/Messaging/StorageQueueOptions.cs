using System.ComponentModel.DataAnnotations;

namespace RealEstate.Common.Messaging;

/// <summary>Azure Storage account with the event queues, from the <c>StorageQueue</c> section.</summary>
public sealed class StorageQueueOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "StorageQueue";

    /// <summary>Secret connection string of the storage account. It has no default.</summary>
    [Required]
    public string? ConnectionString { get; set; }
}
