using Brokerage.App.Services;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Brokerage.Api.Consumers;

/// <summary>Saves a property that a seller opened for brokers.</summary>
public sealed class PropertyOpenedForBrokersConsumer(IOpenPropertyService properties) : IEventConsumer<PropertyOpenedForBrokers>
{
    public Task ConsumeAsync(PropertyOpenedForBrokers opened, CancellationToken cancellationToken) =>
        properties.RecordAsync(opened, cancellationToken);
}
