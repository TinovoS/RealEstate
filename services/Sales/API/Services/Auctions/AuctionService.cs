using Microsoft.Extensions.Options;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;
using Sales.Core.Entities.Auctions;
using Sales.Core.Entities.Transactions;
using Sales.Core.Exceptions;

namespace Sales.Api.Services.Auctions;

/// <summary>Auction rules.</summary>
public sealed partial class AuctionService(
    IAuctionRepository auctionRepository,
    IAuctionPropertyRepository auctionPropertyRepository,
    IAuctionBidRepository auctionBidRepository,
    ITransactionRepository transactionRepository,
    IEventPublisher eventPublisher,
    IOptions<SalesOptions> salesOptions,
    TimeProvider timeProvider,
    ILogger<AuctionService> logger)
{
    /// <summary>Opens an auction. A property gets a new one only when the last one ended without a sale.</summary>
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

        var endsAt = timeProvider.GetUtcNow() + salesOptions.Value.AuctionDuration;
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

    /// <summary>Gets an auction of the broker. Another broker gets the same error as for a missing auction.</summary>
    public async Task<Auction> GetByBrokerAsync(
        Guid brokerId,
        Guid auctionId,
        CancellationToken cancellationToken = default)
    {
        var auction = await auctionRepository.GetByIdAsync(auctionId, cancellationToken);

        if (auction is null || (await GetPropertyAsync(auction, cancellationToken)).BrokerId != brokerId)
        {
            throw new NotFoundException("Auction does not exist.");
        }

        return auction;
    }

    /// <summary>Ends a closed auction when the broker finds no buyer. When the event is not sent, nothing changes.</summary>
    public async Task EndWithoutSaleAsync(
        Guid brokerId,
        Guid auctionId,
        CancellationToken cancellationToken = default)
    {
        var auction = await GetByBrokerAsync(brokerId, auctionId, cancellationToken);
        var transaction = await transactionRepository.GetNewestAsync(auctionId, cancellationToken);

        if (transaction is not null && transaction.Status != TransactionStatus.Declined)
        {
            throw new ConflictException("The auction has a chosen buyer.");
        }

        auction.EndWithoutSale(timeProvider.GetUtcNow());
        await PublishFailedAsync(auction.PropertyId, brokerId, cancellationToken);
        await auctionRepository.UpdateAsync(auction, cancellationToken);

        LogEndedWithoutSale(logger, auctionId);
    }

    /// <summary>Closes all ended auctions. When an event is not sent, the auction stays for the next call.</summary>
    public async Task CloseEndedAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();

        foreach (var auction in await auctionRepository.GetEndedAsync(now, cancellationToken))
        {
            var auctionProperty = await GetPropertyAsync(auction, cancellationToken);
            var highestBid = await auctionBidRepository.GetHighestAsync(auction.Id, cancellationToken);
            var bidCount = highestBid is null ? 0 : highestBid.Number;

            auction.Close(now);

            if (bidCount == 0)
            {
                auction.EndWithoutSale(now);
                await PublishFailedAsync(auction.PropertyId, auctionProperty.BrokerId, cancellationToken);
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
            await auctionRepository.UpdateAsync(auction, cancellationToken);

            LogAuctionClosed(logger, auction.Id, bidCount);
        }
    }

    /// <summary>Tells the other services the result of a sale. When the event is not sent, nothing changes.</summary>
    public async Task SendResultAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        var auction = await GetByBrokerAsync(transaction.BrokerId, transaction.AuctionId, cancellationToken);
        var auctionProperty = await GetPropertyAsync(auction, cancellationToken);

        if (transaction.Status == TransactionStatus.Sold)
        {
            auction.MarkSold(timeProvider.GetUtcNow());
            await eventPublisher.PublishAsync(
                new SaleCompleted
                {
                    SaleId = transaction.Id,
                    PropertyId = transaction.PropertyId,
                    SellerId = auctionProperty.SellerId,
                    BrokerId = transaction.BrokerId,
                    BuyerId = transaction.BuyerId,
                },
                cancellationToken);
        }
        else
        {
            auction.EndWithoutSale(timeProvider.GetUtcNow());
            await PublishFailedAsync(transaction.PropertyId, transaction.BrokerId, cancellationToken);
        }

        await auctionRepository.UpdateAsync(auction, cancellationToken);

        LogResultSent(logger, auction.Id, transaction.Status);
    }

    private async Task<AuctionProperty> GetPropertyAsync(Auction auction, CancellationToken cancellationToken)
    {
        return await auctionPropertyRepository.GetByIdAsync(auction.PropertyId, cancellationToken)
            ?? throw new NotFoundException("Property does not exist.");
    }

    /// <summary>Tells the other services that the property goes back to its broker.</summary>
    private async Task PublishFailedAsync(Guid propertyId, Guid brokerId, CancellationToken cancellationToken)
    {
        await eventPublisher.PublishAsync(
            new SaleFailed
            {
                PropertyId = propertyId,
                BrokerId = brokerId,
            },
            cancellationToken);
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

    [LoggerMessage(LogLevel.Information, "Auction {AuctionId} ended without a sale")]
    private static partial void LogEndedWithoutSale(ILogger logger, Guid auctionId);

    [LoggerMessage(LogLevel.Information, "Result of auction {AuctionId} sent: {Status}")]
    private static partial void LogResultSent(ILogger logger, Guid auctionId, TransactionStatus status);
}
