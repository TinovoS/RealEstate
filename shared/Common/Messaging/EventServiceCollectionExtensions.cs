using Azure.Storage.Queues;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RealEstate.Contracts;

namespace RealEstate.Common.Messaging;

/// <summary>Registration of the events between services.</summary>
public static class EventServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IEventPublisher"/>. The service does not start without <c>StorageQueue:ConnectionString</c>.</summary>
    public static IServiceCollection AddRealEstateEvents(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<StorageQueueOptions>()
            .Bind(configuration.GetSection(StorageQueueOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(provider =>
            new QueueServiceClient(provider.GetRequiredService<IOptions<StorageQueueOptions>>().Value.ConnectionString));
        services.AddSingleton<IEventPublisher, EventQueuePublisher>();

        return services;
    }

    /// <summary>Starts to read the queue <c>{serviceName}-events</c>. Call it after <see cref="AddRealEstateEvents"/>.</summary>
    public static IServiceCollection AddEventConsumers(
        this IServiceCollection services,
        string serviceName,
        Action<EventConsumerRegistry> configure)
    {
        var consumers = new EventConsumerRegistry(services, serviceName);
        configure(consumers);

        services.AddSingleton(consumers);
        services.AddHostedService<EventQueueWorker>();

        return services;
    }
}
