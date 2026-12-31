using Microsoft.Extensions.DependencyInjection;
using Property.Core.Interfaces;

namespace Property.Infrastructure.Microsoft.Azure.BlobStorage;

/// <summary>Blob storage registration.</summary>
public static class BlobStorageServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IImageStorage"/>. The service does not start without <c>BlobStorage:ConnectionString</c>.</summary>
    public static IServiceCollection AddBlobStorageServices(this IServiceCollection services)
    {
        services
            .AddOptions<BlobStorageOptions>()
            .BindConfiguration(BlobStorageOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IImageStorage, BlobImageStorage>();

        return services;
    }
}
