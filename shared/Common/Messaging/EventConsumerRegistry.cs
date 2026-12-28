using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RealEstate.Contracts;

namespace RealEstate.Common.Messaging;

/// <summary>The consumers of one service.</summary>
public sealed class EventConsumerRegistry
{
    private readonly IServiceCollection services;
    private readonly Dictionary<string, Func<IServiceProvider, JsonElement, CancellationToken, Task>> handlers = [];

    internal EventConsumerRegistry(IServiceCollection services, string serviceName)
    {
        this.services = services;
        ServiceName = serviceName;
    }

    /// <summary>Service name, for example <c>property</c>.</summary>
    internal string ServiceName { get; }

    /// <summary>Adds the consumer of an event. The service must be in <see cref="EventListeners"/> for that event.</summary>
    public EventConsumerRegistry Add<TEvent, TConsumer>()
        where TEvent : class
        where TConsumer : class, IEventConsumer<TEvent>
    {
        if (!EventListeners.ByEvent[typeof(TEvent)].Contains(ServiceName))
        {
            throw new InvalidOperationException(
                $"Add '{ServiceName}' to {nameof(EventListeners)} for {typeof(TEvent).Name}. Without it, no copy of the event is sent here.");
        }

        services.AddScoped<IEventConsumer<TEvent>, TConsumer>();
        handlers[typeof(TEvent).Name] = (provider, data, cancellationToken) =>
            provider.GetRequiredService<IEventConsumer<TEvent>>().ConsumeAsync(data.Deserialize<TEvent>()!, cancellationToken);

        return this;
    }

    /// <summary>Gives a queue message to the consumer of its event.</summary>
    internal Task DispatchAsync(IServiceProvider provider, string messageText, CancellationToken cancellationToken)
    {
        var message = JsonSerializer.Deserialize<EventMessage>(messageText)!;

        return handlers.TryGetValue(message.Type, out var handler)
            ? handler(provider, message.Data, cancellationToken)
            : throw new InvalidOperationException($"No consumer for the event {message.Type}.");
    }
}
