using Brokerage.App.Services;
using MassTransit;
using RealEstate.Contracts.Events;

namespace Brokerage.Api.Consumers;

/// <summary>
/// Takes <see cref="PropertyOpenedForBrokers"/> from RabbitMQ (queue <c>brokerage-property-opened-for-brokers</c>).
/// If saving fails, MassTransit tries again (1 s, 5 s, 15 s), then moves the message to the <c>_error</c> queue.
/// </summary>
public sealed class PropertyOpenedForBrokersConsumer(IOpenPropertyService properties) : IConsumer<PropertyOpenedForBrokers>
{
    public Task Consume(ConsumeContext<PropertyOpenedForBrokers> context) =>
        properties.RecordAsync(context.Message, context.CancellationToken);
}
