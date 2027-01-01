using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Auctions;

namespace Sales.Infrastructure.PostgreSql;

/// <summary>Sales tables in <c>main_db</c>.</summary>
public sealed class SalesDbContext(DbContextOptions<SalesDbContext> options) : DbContext(options)
{
    /// <summary>Properties that brokers can sell.</summary>
    public DbSet<AuctionProperty> AuctionProperties => Set<AuctionProperty>();

    /// <summary>Auctions.</summary>
    public DbSet<Auction> Auctions => Set<Auction>();

    /// <summary>Bids of the buyers.</summary>
    public DbSet<AuctionBid> AuctionBids => Set<AuctionBid>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var auctionProperty = modelBuilder.Entity<AuctionProperty>();

        auctionProperty.ToTable("sales_auction_properties");
        auctionProperty.HasKey(property => property.PropertyId);
        auctionProperty.Property(property => property.PropertyId).ValueGeneratedNever();

        var auction = modelBuilder.Entity<Auction>();

        auction.ToTable("sales_auctions");
        auction.Property(entity => entity.Id).ValueGeneratedNever();
        auction.HasOne<AuctionProperty>().WithMany().HasForeignKey(entity => entity.PropertyId);
        auction.HasIndex(entity => entity.PropertyId).IsUnique().HasFilter("\"ClosedAt\" IS NULL");
        auction.Property<uint>("Version").IsRowVersion();

        var auctionBid = modelBuilder.Entity<AuctionBid>();

        auctionBid.ToTable("sales_auction_bids");
        auctionBid.Property(bid => bid.Id).ValueGeneratedNever();
        auctionBid.HasOne<Auction>().WithMany().HasForeignKey(bid => bid.AuctionId);
        auctionBid.HasIndex(bid => new { bid.AuctionId, bid.Number }).IsUnique();
    }
}
