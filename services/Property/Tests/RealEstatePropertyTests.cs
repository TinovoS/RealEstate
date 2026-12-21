using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.Tests;

/// <summary>Creating a property, changing its details and the order of the statuses.</summary>
public sealed class RealEstatePropertyTests
{
    private static readonly DateTimeOffset Later = PropertyTestData.Now.AddHours(1);

    [Fact]
    public void Create_StartsAsDraftWithTrimmedDetails()
    {
        var details = PropertyTestData.Apartment() with { Title = "  Dvoiposoban stan na Vračaru  ", City = " Beograd " };

        var property = RealEstateProperty.Create(PropertyTestData.SellerId, details, PropertyTestData.Now);

        Assert.NotEqual(Guid.Empty, property.Id);
        Assert.Equal(PropertyStatus.Draft, property.Status);
        Assert.Equal(PropertyTestData.SellerId, property.SellerId);
        Assert.Equal("Dvoiposoban stan na Vračaru", property.Title);
        Assert.Equal("Beograd", property.City);
        Assert.Equal(PropertyTestData.Now, property.CreatedAt);
        Assert.Equal(PropertyTestData.Now, property.UpdatedAt);
        Assert.Null(property.RepresentingBrokerId);
        Assert.Null(property.AgreedPrice);
    }

    [Fact]
    public void Create_InvalidDetails_ThrowsWithErrorsByField()
    {
        var details = PropertyTestData.Apartment() with { Title = "", ExpectedPrice = 0 };

        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            RealEstateProperty.Create(PropertyTestData.SellerId, details, PropertyTestData.Now));

        Assert.Contains("Title", error.Errors.Keys);
        Assert.Contains("ExpectedPrice", error.Errors.Keys);
    }

    [Fact]
    public void Create_WithoutSeller_Throws() =>
        Assert.Throws<ArgumentException>(() =>
            RealEstateProperty.Create(Guid.Empty, PropertyTestData.Apartment(), PropertyTestData.Now));

    [Fact]
    public void UpdateDetails_WhileDraft_ReplacesDetails()
    {
        var property = PropertyTestData.Draft();

        property.UpdateDetails(PropertyTestData.Land(), Later);

        Assert.Equal(PropertyType.Land, property.Type);
        Assert.Null(property.Rooms);
        Assert.Equal(Later, property.UpdatedAt);
        Assert.Equal(PropertyTestData.Now, property.CreatedAt);
    }

    [Fact]
    public void UpdateDetails_InvalidDetails_KeepsTheOldOnes()
    {
        var property = PropertyTestData.Draft();

        Assert.Throws<BusinessRuleViolationException>(() =>
            property.UpdateDetails(PropertyTestData.Apartment() with { Title = "" }, Later));

        Assert.Equal("Dvoiposoban stan na Vračaru", property.Title);
        Assert.Equal(PropertyTestData.Now, property.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_AfterOpeningForBrokers_IsAConflict()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);

        var error = Assert.Throws<PropertyStatusConflictException>(() =>
            property.UpdateDetails(PropertyTestData.Apartment(), Later));

        Assert.Equal(PropertyStatus.OpenForBrokers, error.CurrentStatus);
    }

    [Fact]
    public void FullSale_GoesThroughEveryStatus()
    {
        var property = PropertyTestData.Draft();

        property.OpenForBrokers(Later);
        Assert.Equal(PropertyStatus.OpenForBrokers, property.Status);
        Assert.Equal(Later, property.OpenedForBrokersAt);

        property.AssignBroker(PropertyTestData.BrokerId, 205_000m, Later.AddDays(3));
        Assert.Equal(PropertyStatus.Represented, property.Status);
        Assert.Equal(PropertyTestData.BrokerId, property.RepresentingBrokerId);
        Assert.Equal(205_000m, property.AgreedPrice);
        Assert.Equal(Later.AddDays(3), property.RepresentedAt);

        property.MarkListed(Later.AddDays(5));
        Assert.Equal(PropertyStatus.Listed, property.Status);
        Assert.Equal(Later.AddDays(5), property.ListedAt);

        property.MarkSold(Later.AddDays(20));
        Assert.Equal(PropertyStatus.Sold, property.Status);
        Assert.Equal(Later.AddDays(20), property.SoldAt);
        Assert.Equal(Later.AddDays(20), property.UpdatedAt);
    }

    [Fact]
    public void FailedSale_ReturnsToBroker_AndCanBeListedAgain()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);
        property.AssignBroker(PropertyTestData.BrokerId, 205_000m, Later);
        property.MarkListed(Later);

        property.ReturnToBroker(Later.AddDays(30));
        Assert.Equal(PropertyStatus.Represented, property.Status);
        Assert.Equal(PropertyTestData.BrokerId, property.RepresentingBrokerId);

        property.MarkListed(Later.AddDays(31));
        Assert.Equal(PropertyStatus.Listed, property.Status);
        Assert.Equal(Later.AddDays(31), property.ListedAt);
    }

    [Fact]
    public void StatusesCannotBeSkipped()
    {
        var property = PropertyTestData.Draft();

        Assert.Throws<PropertyStatusConflictException>(() => property.AssignBroker(PropertyTestData.BrokerId, 1m, Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.MarkListed(Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.MarkSold(Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.ReturnToBroker(Later));
        Assert.Equal(PropertyStatus.Draft, property.Status);
    }

    [Fact]
    public void OpenForBrokers_Twice_IsAConflict()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);

        Assert.Throws<PropertyStatusConflictException>(() => property.OpenForBrokers(Later));
    }

    [Fact]
    public void SoldProperty_CannotChangeAnyMore()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);
        property.AssignBroker(PropertyTestData.BrokerId, 205_000m, Later);
        property.MarkListed(Later);
        property.MarkSold(Later);

        Assert.Throws<PropertyStatusConflictException>(() => property.ReturnToBroker(Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.MarkListed(Later));
        Assert.Equal(PropertyStatus.Sold, property.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void AssignBroker_WithoutPrice_Throws(decimal price)
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);

        Assert.Throws<ArgumentOutOfRangeException>(() => property.AssignBroker(PropertyTestData.BrokerId, price, Later));
        Assert.Equal(PropertyStatus.OpenForBrokers, property.Status);
    }
}
