using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Property.Core.Interfaces;

namespace Property.Infrastructure.Images;

/// <summary>Registration of the image file storage.</summary>
public static class ImageStorageServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IImageStorage"/> on the local disk, with the <c>ImageStorage</c> settings checked at startup.</summary>
    public static IServiceCollection AddImageStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ImageStorageOptions>()
            .Bind(configuration.GetSection(ImageStorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IImageStorage, LocalDiskImageStorage>();
        return services;
    }
}
