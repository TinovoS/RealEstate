using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Property.Core.Entities;
using Property.Core.Search;
using Property.Infrastructure.Data;
using Property.Infrastructure.Data.Repositories;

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
    public void NewImageOfALoadedProperty_IsInserted_NotUpdated()
    {
        using var factory = new PropertyApiFactory();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<PropertyDbContext>();
        var property = PropertyTestData.Draft();
        database.Attach(property); // as if it had just been read from the database

        var image = property.AddImage(Core.Enums.ImageFileType.Jpeg, 1000, PropertyTestData.Now.AddMinutes(1));
        database.ChangeTracker.DetectChanges();

        // Found during a real upload: with a generated key EF chose Modified, sent an UPDATE and the save failed.
        // The property row changes too (UpdatedAt), so its xmin guards the image limit against two uploads at once.
        Assert.Equal(EntityState.Added, database.Entry(image).State);
        Assert.Equal(EntityState.Modified, database.Entry(property).State);
    }

    [Theory]
    [InlineData(PropertySort.Newest)]
    [InlineData(PropertySort.PriceLowToHigh)]
    [InlineData(PropertySort.PriceHighToLow)]
    [InlineData(PropertySort.LargestArea)]
    public void SearchQuery_IsTranslatedToSql(PropertySort sort)
    {
        using var factory = new PropertyApiFactory();
        using var scope = factory.Services.CreateScope();
        var repository = new PropertyRepository(scope.ServiceProvider.GetRequiredService<PropertyDbContext>());
        var criteria = new PropertySearchCriteria
        {
            Statuses = RealEstateProperty.PublicStatuses,
            City = "Beograd",
            Municipality = "Vračar",
            Type = Core.Enums.PropertyType.Apartment,
            MinPrice = 1,
            MaxPrice = 500_000,
            MinAreaM2 = 20,
            MaxAreaM2 = 200,
            MinRooms = 1,
            MaxRooms = 5,
            Sort = sort,
            Page = 2,
        };

        // ToQueryString builds the SQL without a database; it throws when EF cannot translate the LINQ.
        var sql = repository.BuildPageQuery(criteria).ToQueryString();

        Assert.Contains("lower(", sql);
        Assert.Contains("property_properties", sql);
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
