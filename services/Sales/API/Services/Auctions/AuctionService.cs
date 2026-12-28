using Microsoft.Extensions.Options;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;
using Sales.Core.Entities.Auctions;
using Sales.Core.Exceptions;

namespace Sales.Api.Services.Auctions;

/// <summary>Auction rules.</summary>
public sealed partial class AuctionService(
    IAuctionRepository auctionRepository,
    IAuctionPropertyRepository auctionPropertyRepository,
    IEventPublisher eventPublisher,
    IOptions<AuctionOptions> auctionOptions,
    TimeProvider timeProvider,
    ILogger<AuctionService> logger)
{
    /// <summary>Opens an auction. Another broker's property does not exist for the caller.</summary>
    public async Task<Auction> OpenAsync(
        Guid brokerId,
        Guid propertyId,
        int startingPrice,
        int minimumStep,
        CancellationToken cancellationToken = default)
    {
        var auctionProperty = await auctionPropertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (auctionProperty?.BrokerId != brokerId)
        {
            throw new NotFoundException("Property does not exist.");
        }

        var endsAt = timeProvider.GetUtcNow() + auctionOptions.Value.Duration;
        var auction = new Auction(Guid.CreateVersion7(), propertyId, startingPrice, minimumStep, endsAt);
        await auctionRepository.AddAsync(auction, cancellationToken);

        LogAuctionOpened(logger, auction.Id, propertyId);
        await PublishOpenedAsync(auction);

        return auction;
    }

    /// <summary>Tells the other services. The auction stays open when this fails or the caller disconnects.</summary>
    private async Task PublishOpenedAsync(Auction auction)
    {
        try
        {
            await eventPublisher.PublishAsync(
                new AuctionOpened
                {
                    PropertyId = auction.PropertyId,
                    AuctionId = auction.Id,
                    EndsAt = auction.EndsAt,
                },
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogPublishFailed(logger, exception, auction.Id);
        }
    }

    [LoggerMessage(LogLevel.Information, "Auction {AuctionId} opened for property {PropertyId}")]
    private static partial void LogAuctionOpened(ILogger logger, Guid auctionId, Guid propertyId);

    [LoggerMessage(LogLevel.Error, "Auction {AuctionId} is open, but the event was not published")]
    private static partial void LogPublishFailed(ILogger logger, Exception exception, Guid auctionId);
}
