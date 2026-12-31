using Azure;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;
using Property.Core.Interfaces;

namespace Property.Infrastructure.Microsoft.Azure.BlobStorage;

/// <summary>Keeps the uploaded files in a private blob container.</summary>
internal sealed class BlobImageStorage(IOptions<BlobStorageOptions> options) : IImageStorage
{
    private const string ContainerName = "property-files";

    private readonly BlobContainerClient container = new(options.Value.ConnectionString, ContainerName);

    /// <inheritdoc />
    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await container.GetBlobClient(key).UploadAsync(content, overwrite: true, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            return await container.GetBlobClient(key).OpenReadAsync(cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await container.GetBlobClient(key).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }
}
