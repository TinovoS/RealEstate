using Brokerage.Infrastructure.Data;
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
}
