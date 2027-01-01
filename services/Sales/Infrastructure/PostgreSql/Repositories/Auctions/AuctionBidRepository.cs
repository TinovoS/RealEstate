using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql.Repositories.Auctions;

/// <summary><see cref="IAuctionBidRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class AuctionBidRepository(SalesDbContext salesDbContext)
    : Repository<AuctionBid>(salesDbContext), IAuctionBidRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "Another bid came first. Check the highest bid and try again.";

    /// <inheritdoc />
    protected override string ConcurrentChangeMessage => "The bid changed at the same time. Try again.";

    /// <inheritdoc />
    public async Task<AuctionBid?> GetHighestAsync(Guid auctionId, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.AuctionBids
            .Where(bid => bid.AuctionId == auctionId)
            .OrderByDescending(bid => bid.Number)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<AuctionBid>> GetByAuctionAsync(Guid auctionId, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.AuctionBids
            .Where(bid => bid.AuctionId == auctionId)
            .OrderByDescending(bid => bid.Number)
            .ToListAsync(cancellationToken);
    }
}
