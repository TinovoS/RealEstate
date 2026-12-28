using Property.Api.Services.Properties;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>Marks the property sold.</summary>
public sealed class SaleCompletedConsumer(PropertyBrokerService propertyBrokerService) : IEventConsumer<SaleCompleted>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(SaleCompleted @event, CancellationToken cancellationToken)
    {
        await propertyBrokerService.MarkSoldAsync(@event, cancellationToken);
    }
}
