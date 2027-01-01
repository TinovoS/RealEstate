using RealEstate.Contracts.Events;
using Sales.Core.Entities.Auctions;

namespace Sales.Api.Services.Auctions;

/// <summary>Properties that brokers can sell in an auction.</summary>
public sealed partial class AuctionPropertyService(
    IAuctionPropertyRepository auctionPropertyRepository,
    ILogger<AuctionPropertyService> logger)
{
    /// <summary>Saves the property from a signed contract. A repeated event changes nothing.</summary>
    public async Task AddFromContractAsync(BrokerContractSigned contract, CancellationToken cancellationToken = default)
    {
        if (await auctionPropertyRepository.GetByIdAsync(contract.PropertyId, cancellationToken) is not null)
        {
            return;
        }

        var auctionProperty = new AuctionProperty(
            contract.PropertyId,
            contract.SellerId,
            contract.BrokerId,
            contract.BrokerEmail);
        await auctionPropertyRepository.AddAsync(auctionProperty, cancellationToken);

        LogPropertyAdded(logger, auctionProperty.PropertyId, auctionProperty.BrokerId);
    }

    [LoggerMessage(LogLevel.Information, "Property {PropertyId} added for broker {BrokerId}")]
    private static partial void LogPropertyAdded(ILogger logger, Guid propertyId, Guid brokerId);
}
