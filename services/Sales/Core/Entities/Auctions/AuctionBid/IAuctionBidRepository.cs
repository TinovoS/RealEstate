namespace Sales.Core.Entities.Auctions;

/// <summary>Bid storage.</summary>
public interface IAuctionBidRepository : IRepository<AuctionBid>
{
    /// <summary>Returns null when the auction has no bids.</summary>
    Task<AuctionBid?> GetHighestAsync(Guid auctionId, CancellationToken cancellationToken = default);

    /// <summary>Returns all bids of an auction, the highest first.</summary>
    Task<List<AuctionBid>> GetByAuctionAsync(Guid auctionId, CancellationToken cancellationToken = default);
}
