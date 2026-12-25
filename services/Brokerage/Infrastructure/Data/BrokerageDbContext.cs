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

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BrokerageDbContext).Assembly);
    }
}
