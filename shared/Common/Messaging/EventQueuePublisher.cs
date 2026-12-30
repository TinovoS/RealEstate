using System.Text.Json;
using Azure.Storage.Queues;
using RealEstate.Contracts;

namespace RealEstate.Common.Messaging;

/// <summary><see cref="IEventPublisher"/> over Azure Storage queues: one copy for each listening service.</summary>
internal sealed class EventQueuePublisher(QueueServiceClient queueServiceClient) : IEventPublisher
{
    /// <summary>Keeps a message until a service handles it. The Azure default is 7 days.</summary>
    internal static readonly TimeSpan NeverExpires = TimeSpan.FromSeconds(-1);

    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : class
    {
        var message = JsonSerializer.Serialize(new EventMessage
        {
            Type = typeof(TEvent).Name,
            Data = JsonSerializer.SerializeToElement(@event),
        });

        foreach (var serviceName in EventListeners.ByEvent[typeof(TEvent)])
        {
            var queue = queueServiceClient.GetQueueClient(QueueNameFor(serviceName));
            await queue.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
            await queue.SendMessageAsync(message, timeToLive: NeverExpires, cancellationToken: cancellationToken);
        }
    }

    /// <summary>Name of the queue with all events for a service, for example <c>property-events</c>.</summary>
    internal static string QueueNameFor(string serviceName)
    {
        return $"{serviceName}-events";
    }
}
