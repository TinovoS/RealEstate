using Brokerage.Core.Entities;
using Brokerage.Infrastructure.Data;
using Brokerage.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Brokerage.Tests;

/// <summary>The EF model, checked without a database.</summary>
public sealed class DatabaseModelTests
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>();

        // Fails when someone changes an entity or configuration and forgets `dotnet ef migrations add`.
        Assert.False(database.Database.HasPendingModelChanges());
    }

    [Fact]
    public void EveryTable_StartsWithBrokeragePrefix()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>();

        var tables = database.Model.GetEntityTypes().Select(entity => entity.GetTableName()).ToList();

        Assert.Contains("brokerage_open_properties", tables);
        Assert.Contains("brokerage_broker_offers", tables);
        Assert.Contains("brokerage_contracts", tables);
        Assert.All(tables, table => Assert.StartsWith("brokerage_", table));
    }

    [Fact]
    public void MigrationHistory_HasItsOwnTable()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>();

        // Property, Brokerage and Sales share main_db; one shared history table would mix their migrations.
        var script = database.Database.GenerateCreateScript();
        Assert.DoesNotContain("__EFMigrationsHistory\"", script);
        Assert.Equal("__EFMigrationsHistory_Brokerage", BrokerageDbContext.MigrationsHistoryTable);
    }

    [Fact]
    public void OnePendingOffer_IsGuardedByAPartialUniqueIndex()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var entity = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>().Model.FindEntityType(typeof(BrokerOffer))!;

        var index = entity.GetIndexes().Single(i => i.GetDatabaseName() == BrokerOfferConfiguration.OnePendingOfferIndex);

        Assert.True(index.IsUnique);
        Assert.Equal(["PropertyId", "BrokerId"], index.Properties.Select(p => p.Name));
        Assert.Equal("\"Status\" = 'Pending'", index.GetFilter());
        Assert.Equal(typeof(string), entity.FindProperty("Status")!.GetProviderClrType());
    }

    [Fact]
    public void NewOffer_IsInserted_NotUpdated()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>();
        var offer = BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 100_000m, "Dobra poruka za prodavca.", BrokerageTestData.Now.AddDays(1), BrokerageTestData.Now);

        database.BrokerOffers.Add(offer);

        Assert.Equal(EntityState.Added, database.Entry(offer).State);
    }

    [Fact]
    public void OpenProperty_HasARowVersion()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var entity = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>().Model.FindEntityType(typeof(OpenProperty))!;

        // Two offers accepted at the same moment both change this row; xmin lets only the first one save.
        var version = entity.FindProperty("Version")!;
        Assert.True(version.IsConcurrencyToken);
        Assert.Equal("xmin", version.GetColumnName());
    }

    [Fact]
    public void OneContractPerProperty_IsGuardedByAUniqueIndex()
    {
        using var factory = new BrokerageApiFactory();
        using var scope = factory.Services.CreateScope();
        var entity = scope.ServiceProvider.GetRequiredService<BrokerageDbContext>().Model.FindEntityType(typeof(RepresentationContract))!;

        var index = entity.GetIndexes().Single(i => i.GetDatabaseName() == RepresentationContractConfiguration.OneContractPerPropertyIndex);

        Assert.True(index.IsUnique);
        Assert.Equal(["PropertyId"], index.Properties.Select(p => p.Name));
    }
}
