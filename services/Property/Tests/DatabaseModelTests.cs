using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Property.Core.Entities;
using Property.Infrastructure.Data;

namespace Property.Tests;

/// <summary>The EF model, checked without a database.</summary>
public sealed class DatabaseModelTests
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var factory = new PropertyApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<PropertyDbContext>();

        // Fails when someone changes an entity or configuration and forgets `dotnet ef migrations add`.
        Assert.False(database.Database.HasPendingModelChanges());
    }

    [Fact]
    public void EveryTable_StartsWithPropertyPrefix()
    {
        using var factory = new PropertyApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<PropertyDbContext>();

        var tables = database.Model.GetEntityTypes().Select(entity => entity.GetTableName()).ToList();

        Assert.Contains("property_properties", tables);
        Assert.All(tables, table => Assert.StartsWith("property_", table));
    }

    [Fact]
    public void EnumsAreStoredAsText()
    {
        using var factory = new PropertyApiFactory();
        using var scope = factory.Services.CreateScope();
        var entity = scope.ServiceProvider.GetRequiredService<PropertyDbContext>().Model.FindEntityType(typeof(RealEstateProperty))!;

        foreach (var name in new[] { "Status", "Type", "Heating", "Condition" })
        {
            Assert.Equal(typeof(string), entity.FindProperty(name)!.GetProviderClrType());
        }
    }
}
