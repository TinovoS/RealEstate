using Property.Api.Services.Properties;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>Gives the property back to the broker after a failed sale.</summary>
public sealed class SaleFailedConsumer(PropertyBrokerService propertyBrokerService) : IEventConsumer<SaleFailed>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(SaleFailed @event, CancellationToken cancellationToken)
    {
        await propertyBrokerService.ReturnToBrokerAsync(@event, cancellationToken);
    }
}
