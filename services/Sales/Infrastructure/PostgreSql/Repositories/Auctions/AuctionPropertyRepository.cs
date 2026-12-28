using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql.Repositories.Auctions;

/// <summary><see cref="IAuctionPropertyRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class AuctionPropertyRepository(SalesDbContext salesDbContext)
    : Repository<AuctionProperty>(salesDbContext), IAuctionPropertyRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "The property is already saved.";
}
