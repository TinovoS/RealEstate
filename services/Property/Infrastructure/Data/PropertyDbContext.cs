using Microsoft.EntityFrameworkCore;
using Property.Core.Entities;

namespace Property.Infrastructure.Data;

/// <summary>
/// Property's part of <c>main_db</c>. Every table starts with <c>property_</c>, and the migration history
/// has its own table, so Brokerage and Sales can share the database without touching these tables.
/// </summary>
public sealed class PropertyDbContext(DbContextOptions<PropertyDbContext> options) : DbContext(options)
{
    /// <summary>The migration history table of this service.</summary>
    public const string MigrationsHistoryTable = "__EFMigrationsHistory_Property";

    /// <summary>Properties (<c>property_properties</c>).</summary>
    public DbSet<RealEstateProperty> Properties => Set<RealEstateProperty>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PropertyDbContext).Assembly);
    }
}
