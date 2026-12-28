namespace RealEstate.Contracts;

/// <summary>Publishes an event to every service in <see cref="EventListeners"/>.</summary>
public interface IEventPublisher
{
    /// <summary>Publishes the event. It returns when the queues have the message, not when it is handled.</summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : class;
}
