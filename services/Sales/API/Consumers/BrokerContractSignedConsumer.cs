using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;
using Sales.Api.Services.Auctions;

namespace Sales.Api.Consumers;

/// <summary>Saves the property from a signed contract.</summary>
public sealed class BrokerContractSignedConsumer(AuctionPropertyService auctionPropertyService) : IEventConsumer<BrokerContractSigned>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(BrokerContractSigned @event, CancellationToken cancellationToken)
    {
        await auctionPropertyService.AddFromContractAsync(@event, cancellationToken);
    }
}
