using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql.Repositories.Auctions;

/// <summary><see cref="IAuctionRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class AuctionRepository(SalesDbContext salesDbContext)
    : Repository<Auction>(salesDbContext), IAuctionRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "The property already has an auction.";

    /// <inheritdoc />
    protected override string ConcurrentChangeMessage => "The auction changed at the same time. Try again.";

    /// <inheritdoc />
    public async Task<Auction?> GetNewestAsync(Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Auctions
            .Where(auction => auction.PropertyId == propertyId)
            .OrderByDescending(auction => auction.EndsAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Auction>> GetOpenAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Auctions
            .Where(auction => auction.EndsAt > now)
            .OrderBy(auction => auction.EndsAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Auction>> GetEndedAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Auctions
            .Where(auction => auction.ClosedAt == null && auction.EndsAt <= now)
            .ToListAsync(cancellationToken);
    }
}
