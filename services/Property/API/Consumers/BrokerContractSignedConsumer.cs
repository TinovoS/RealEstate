using Property.App.Services;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>Gives the property to the broker from the signed contract.</summary>
public sealed class BrokerContractSignedConsumer(IBrokerPropertyService brokerProperties) : IEventConsumer<BrokerContractSigned>
{
    public Task ConsumeAsync(BrokerContractSigned signed, CancellationToken cancellationToken) =>
        brokerProperties.AssignBrokerAsync(signed, cancellationToken);
}
