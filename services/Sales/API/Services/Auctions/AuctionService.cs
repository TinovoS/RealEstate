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
    IAuctionBidRepository auctionBidRepository,
    IEventPublisher eventPublisher,
    IOptions<AuctionOptions> auctionOptions,
    TimeProvider timeProvider,
    ILogger<AuctionService> logger)
{
    /// <summary>Opens an auction. A property gets a new one only when the last one ended without bids.</summary>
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

        var newestAuction = await auctionRepository.GetNewestAsync(propertyId, cancellationToken);

        if (newestAuction is not null
            && await auctionBidRepository.GetHighestAsync(newestAuction.Id, cancellationToken) is not null)
        {
            throw new ConflictException("The property already has an auction.");
        }

        var endsAt = timeProvider.GetUtcNow() + auctionOptions.Value.Duration;
        var auction = new Auction(Guid.CreateVersion7(), propertyId, startingPrice, minimumStep, endsAt);
        await auctionRepository.AddAsync(auction, cancellationToken);

        LogAuctionOpened(logger, auction.Id, propertyId);
        await PublishOpenedAsync(auction);

        return auction;
    }

    /// <summary>Gets the auctions that have not ended, the first to end first.</summary>
    public async Task<List<Auction>> GetOpenAsync(CancellationToken cancellationToken = default)
    {
        return await auctionRepository.GetOpenAsync(timeProvider.GetUtcNow(), cancellationToken);
    }

    /// <summary>Gets the newest auction of a property, open or ended.</summary>
    public async Task<Auction> GetNewestAsync(Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await auctionRepository.GetNewestAsync(propertyId, cancellationToken)
            ?? throw new NotFoundException("The property has no auction.");
    }

    /// <summary>Closes all ended auctions. When an event is not sent, the auction stays for the next call.</summary>
    public async Task CloseEndedAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        foreach (var auction in await auctionRepository.GetEndedAsync(now, cancellationToken))
        {
            var bidCount = await PublishClosedAsync(auction, cancellationToken);

            auction.Close(now);
            await auctionRepository.UpdateAsync(auction, cancellationToken);

            LogAuctionClosed(logger, auction.Id, bidCount);
        }
    }

    /// <summary>Tells the other services and returns the number of bids. Without bids, the sale failed.</summary>
    private async Task<int> PublishClosedAsync(Auction auction, CancellationToken cancellationToken)
    {
        var auctionProperty = await auctionPropertyRepository.GetByIdAsync(auction.PropertyId, cancellationToken)
            ?? throw new NotFoundException("Property does not exist.");
        var highestBid = await auctionBidRepository.GetHighestAsync(auction.Id, cancellationToken);
        var bidCount = highestBid is null ? 0 : highestBid.Number;

        if (bidCount == 0)
        {
            await eventPublisher.PublishAsync(
                new SaleFailed
                {
                    PropertyId = auction.PropertyId,
                    BrokerId = auctionProperty.BrokerId,
                },
                cancellationToken);
        }

        await eventPublisher.PublishAsync(
            new AuctionClosed
            {
                AuctionId = auction.Id,
                PropertyId = auction.PropertyId,
                BrokerEmail = auctionProperty.BrokerEmail,
                BidCount = bidCount,
            },
            cancellationToken);

        return bidCount;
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

    [LoggerMessage(LogLevel.Information, "Auction {AuctionId} closed with {BidCount} bids")]
    private static partial void LogAuctionClosed(ILogger logger, Guid auctionId, int bidCount);
}
