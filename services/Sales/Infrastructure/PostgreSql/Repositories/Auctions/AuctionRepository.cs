using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql.Repositories.Auctions;

/// <summary><see cref="IAuctionRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class AuctionRepository(SalesDbContext salesDbContext)
    : Repository<Auction>(salesDbContext), IAuctionRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "The property already has an auction.";
}
