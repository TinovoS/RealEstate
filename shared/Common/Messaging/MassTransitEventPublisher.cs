using MassTransit;
using RealEstate.Contracts;

namespace RealEstate.Common.Messaging;

/// <summary>Publishes events through MassTransit, so App services only know <see cref="IEventPublisher"/>.</summary>
internal sealed class MassTransitEventPublisher(IPublishEndpoint publishEndpoint) : IEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : class =>
        publishEndpoint.Publish(@event, cancellationToken);
}
