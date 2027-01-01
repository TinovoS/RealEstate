using Sales.Core.Entities.Auctions;
using Sales.Core.Exceptions;

namespace Sales.Api.Services.Auctions;

/// <summary>Bids of the buyers.</summary>
public sealed partial class AuctionBidService(
    IAuctionRepository auctionRepository,
    IAuctionBidRepository auctionBidRepository,
    AuctionService auctionService,
    TimeProvider timeProvider,
    ILogger<AuctionBidService> logger)
{
    /// <summary>Places a bid. Only one of two bids at the same time is saved.</summary>
    public async Task<AuctionBid> PlaceAsync(
        Guid buyerId,
        Guid auctionId,
        int amount,
        CancellationToken cancellationToken = default)
    {
        var auction = await GetAuctionAsync(auctionId, cancellationToken);
        var highestBid = await auctionBidRepository.GetHighestAsync(auctionId, cancellationToken);

        var bid = auction.PlaceBid(buyerId, amount, highestBid, timeProvider.GetUtcNow());
        await auctionBidRepository.AddAsync(bid, cancellationToken);

        LogBidPlaced(logger, bid.Number, auctionId, buyerId);

        return bid;
    }

    /// <summary>Gets all bids of an auction, the highest first.</summary>
    public async Task<List<AuctionBid>> GetByAuctionAsync(Guid auctionId, CancellationToken cancellationToken = default)
    {
        await GetAuctionAsync(auctionId, cancellationToken);

        return await auctionBidRepository.GetByAuctionAsync(auctionId, cancellationToken);
    }

    /// <summary>Gets the highest bid of each buyer for the broker of the auction, the highest first.</summary>
    public async Task<List<AuctionBid>> GetBuyersAsync(
        Guid brokerId,
        Guid auctionId,
        CancellationToken cancellationToken = default)
    {
        await auctionService.GetByBrokerAsync(brokerId, auctionId, cancellationToken);

        var bids = await auctionBidRepository.GetByAuctionAsync(auctionId, cancellationToken);

        return bids.DistinctBy(bid => bid.BuyerId).ToList();
    }

    private async Task<Auction> GetAuctionAsync(Guid auctionId, CancellationToken cancellationToken)
    {
        return await auctionRepository.GetByIdAsync(auctionId, cancellationToken)
            ?? throw new NotFoundException("Auction does not exist.");
    }

    [LoggerMessage(LogLevel.Information, "Bid {BidNumber} placed in auction {AuctionId} by buyer {BuyerId}")]
    private static partial void LogBidPlaced(ILogger logger, int bidNumber, Guid auctionId, Guid buyerId);
}
