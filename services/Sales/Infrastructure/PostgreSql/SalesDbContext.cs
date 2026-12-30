using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql;

/// <summary>Sales tables in <c>main_db</c>.</summary>
public sealed class SalesDbContext(DbContextOptions<SalesDbContext> options) : DbContext(options)
{
    /// <summary>Properties that brokers can sell.</summary>
    public DbSet<AuctionProperty> AuctionProperties => Set<AuctionProperty>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var auctionProperty = modelBuilder.Entity<AuctionProperty>();

        auctionProperty.ToTable("sales_auction_properties");
        auctionProperty.HasKey(property => property.PropertyId);
        auctionProperty.Property(property => property.PropertyId).ValueGeneratedNever();
    }
}
