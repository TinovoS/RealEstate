using Property.Api.Services.Properties;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>Gives the property to the broker from the signed contract.</summary>
public sealed class BrokerContractSignedConsumer(PropertyBrokerService propertyBrokerService) : IEventConsumer<BrokerContractSigned>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(BrokerContractSigned @event, CancellationToken cancellationToken)
    {
        await propertyBrokerService.AssignBrokerAsync(@event, cancellationToken);
    }
}
