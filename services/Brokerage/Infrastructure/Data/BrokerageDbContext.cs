using Brokerage.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Brokerage.Infrastructure.Data;

/// <summary>
/// Brokerage's part of <c>main_db</c>. Every table starts with <c>brokerage_</c>, and the migration history
/// has its own table, so Property and Sales can share the database without touching these tables.
/// </summary>
public sealed class BrokerageDbContext(DbContextOptions<BrokerageDbContext> options) : DbContext(options)
{
    /// <summary>The migration history table of this service.</summary>
    public const string MigrationsHistoryTable = "__EFMigrationsHistory_Brokerage";

    /// <summary>Properties open for broker offers (<c>brokerage_open_properties</c>).</summary>
    public DbSet<OpenProperty> OpenProperties => Set<OpenProperty>();

    /// <summary>Broker offers (<c>brokerage_broker_offers</c>).</summary>
    public DbSet<BrokerOffer> BrokerOffers => Set<BrokerOffer>();

    /// <summary>Representation contracts (<c>brokerage_contracts</c>).</summary>
    public DbSet<RepresentationContract> Contracts => Set<RepresentationContract>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BrokerageDbContext).Assembly);
    }
}
