namespace Sales.Core.Entities.Auctions;

/// <summary>Auction storage.</summary>
public interface IAuctionRepository : IRepository<Auction>
{
    /// <summary>Returns the newest auction of a property, or null when it never had one.</summary>
    Task<Auction?> GetNewestAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>Returns the auctions that have not ended, the first to end first.</summary>
    Task<List<Auction>> GetOpenAsync(DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Returns the auctions that have ended but are not closed.</summary>
    Task<List<Auction>> GetEndedAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
