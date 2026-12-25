using MassTransit;
using Property.App.Services;
using RealEstate.Contracts.Events;

namespace Property.Api.Consumers;

/// <summary>
/// Takes <see cref="BrokerContractSigned"/> from RabbitMQ (queue <c>property-broker-contract-signed</c>, PR-6).
/// If it fails, MassTransit tries again (1 s, 5 s, 15 s), then moves the message to the <c>_error</c> queue.
/// </summary>
public sealed class BrokerContractSignedConsumer(IBrokerPropertyService brokerProperties) : IConsumer<BrokerContractSigned>
{
    public Task Consume(ConsumeContext<BrokerContractSigned> context) =>
        brokerProperties.AssignBrokerAsync(context.Message, context.CancellationToken);
}
