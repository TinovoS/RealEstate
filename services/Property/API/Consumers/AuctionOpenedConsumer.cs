using Property.Api.Services.Properties;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>Lists the property when its auction opens.</summary>
public sealed class AuctionOpenedConsumer(PropertyBrokerService propertyBrokerService) : IEventConsumer<AuctionOpened>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(AuctionOpened @event, CancellationToken cancellationToken)
    {
        await propertyBrokerService.MarkListedAsync(@event, cancellationToken);
    }
}
