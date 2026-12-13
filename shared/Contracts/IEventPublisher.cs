namespace RealEstate.Contracts;

/// <summary>
/// Publishes an event to every service that listens for it (over RabbitMQ).
/// App services depend on this interface only; <c>AddRealEstateBus</c> in <c>shared/Common</c> registers the implementation.
/// </summary>
public interface IEventPublisher
{
    /// <summary>Publishes the event. It returns when RabbitMQ has taken the message, not when it is handled.</summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : class;
}
