using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Auctions;
using Sales.Core.Entities.Transactions;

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

    /// <summary>Agreements between brokers and chosen buyers.</summary>
    public DbSet<Transaction> Transactions => Set<Transaction>();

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
        auction.HasIndex(entity => entity.PropertyId).IsUnique().HasFilter("\"FailedAt\" IS NULL");
        auction.Property<uint>("Version").IsRowVersion();

        var auctionBid = modelBuilder.Entity<AuctionBid>();

        auctionBid.ToTable("sales_auction_bids");
        auctionBid.Property(bid => bid.Id).ValueGeneratedNever();
        auctionBid.HasOne<Auction>().WithMany().HasForeignKey(bid => bid.AuctionId);
        auctionBid.HasIndex(bid => new { bid.AuctionId, bid.Number }).IsUnique();

        var transaction = modelBuilder.Entity<Transaction>();

        transaction.ToTable("sales_transactions");
        transaction.Property(entity => entity.Id).ValueGeneratedNever();
        transaction.Property(entity => entity.BrokerOutcome).HasConversion<string>();
        transaction.Property(entity => entity.BuyerOutcome).HasConversion<string>();
        transaction.HasOne<Auction>().WithMany().HasForeignKey(entity => entity.AuctionId);
        transaction.HasIndex(entity => entity.AuctionId).IsUnique().HasFilter("\"DeclinedAt\" IS NULL");
        transaction.HasIndex(entity => entity.BrokerId);
        transaction.HasIndex(entity => entity.BuyerId);
        transaction.Property<uint>("Version").IsRowVersion();
    }
}
