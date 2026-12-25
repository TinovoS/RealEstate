namespace RealEstate.Common.Messaging;

/// <summary>Handles one event type. The same event can arrive two times, so the second time must change nothing.</summary>
public interface IEventConsumer<in TEvent>
    where TEvent : class
{
    /// <summary>Handles the event. An exception makes the queue deliver it again later.</summary>
    Task ConsumeAsync(TEvent @event, CancellationToken cancellationToken);
}
