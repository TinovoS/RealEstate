using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.Tests;

/// <summary>The broker's listing in the domain: who may change the listing in which status.</summary>
public sealed class BrokerListingTests
{
    private static readonly Guid BrokerId = PropertyTestData.BrokerId;
    private static readonly Guid SellerId = PropertyTestData.SellerId;

    [Fact]
    public void UpdateListing_Represented_ChangesTheDetails_ButKeepsTheExpectedPrice()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);
        var later = PropertyTestData.Now.AddDays(1);

        property.UpdateListing(PropertyTestData.Apartment() with { Title = "Novi naslov od brokera", ExpectedPrice = 1m }, later);

        Assert.Equal("Novi naslov od brokera", property.Title);
        Assert.Equal(210_000m, property.ExpectedPrice);
        Assert.Equal(later, property.UpdatedAt);
    }

    [Theory]
    [InlineData(PropertyStatus.Draft)]
    [InlineData(PropertyStatus.OpenForBrokers)]
    [InlineData(PropertyStatus.Listed)]
    [InlineData(PropertyStatus.Sold)]
    public void UpdateListing_NotRepresented_Conflicts(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);

        Assert.Throws<PropertyStatusConflictException>(() => property.UpdateListing(PropertyTestData.Apartment(), PropertyTestData.Now));
    }

    [Fact]
    public void UpdateListing_BrokenRules_Fail()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        Assert.Throws<BusinessRuleViolationException>(() =>
            property.UpdateListing(PropertyTestData.Apartment() with { Title = "" }, PropertyTestData.Now));
    }

    [Theory]
    [InlineData(PropertyStatus.Draft, true, false)]
    [InlineData(PropertyStatus.OpenForBrokers, false, false)]
    [InlineData(PropertyStatus.Represented, false, true)]
    [InlineData(PropertyStatus.Listed, false, false)]
    [InlineData(PropertyStatus.Sold, false, false)]
    public void CanBeEditedBy_SellerWhileDraft_BrokerWhileRepresented(PropertyStatus status, bool seller, bool broker)
    {
        var property = PropertyFactory.InStatus(status);

        Assert.Equal(seller, property.CanBeEditedBy(SellerId));
        Assert.Equal(broker, property.CanBeEditedBy(BrokerId));
        Assert.False(property.CanBeEditedBy(Guid.NewGuid()));
    }

    [Fact]
    public void Images_Represented_CanChange()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        var first = property.AddImage(ImageFileType.Jpeg, 1000, PropertyTestData.Now);
        var second = property.AddImage(ImageFileType.Png, 1000, PropertyTestData.Now);
        property.SetCoverImage(second.Id, PropertyTestData.Now);
        property.ReorderImages([second.Id, first.Id], PropertyTestData.Now);
        property.RemoveImage(first.Id, PropertyTestData.Now);

        Assert.Equal(second.Id, Assert.Single(property.Images).Id);
    }

    [Theory]
    [InlineData(PropertyStatus.OpenForBrokers)]
    [InlineData(PropertyStatus.Listed)]
    public void Images_OpenForBrokersOrListed_Conflict(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);

        Assert.Throws<PropertyStatusConflictException>(() => property.AddImage(ImageFileType.Jpeg, 1000, PropertyTestData.Now));
    }
}
