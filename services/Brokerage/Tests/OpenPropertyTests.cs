using Brokerage.Core.Entities;

namespace Brokerage.Tests;

public sealed class OpenPropertyTests
{
    [Fact]
    public void Create_KeepsTheEventData()
    {
        var propertyId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var property = OpenProperty.Create(propertyId, sellerId, "  Stan na Vračaru ", " Beograd ", BrokerageTestData.Now);

        Assert.Equal(propertyId, property.PropertyId);
        Assert.Equal(sellerId, property.SellerId);
        Assert.Equal("Stan na Vračaru", property.Title);
        Assert.Equal("Beograd", property.City);
        Assert.Equal(BrokerageTestData.Now, property.OpenedAt);
        Assert.True(property.IsOwnedBy(sellerId));
        Assert.False(property.IsOwnedBy(Guid.NewGuid()));
    }

    [Fact]
    public void Create_TooLongText_IsCut()
    {
        var property = OpenProperty.Create(Guid.NewGuid(), Guid.NewGuid(), new string('a', 500), new string('b', 500), BrokerageTestData.Now);

        Assert.Equal(OpenProperty.MaxTitleLength, property.Title.Length);
        Assert.Equal(OpenProperty.MaxCityLength, property.City.Length);
    }

    [Fact]
    public void Create_EmptyIds_Fail()
    {
        Assert.Throws<ArgumentException>(() => OpenProperty.Create(Guid.Empty, Guid.NewGuid(), "Stan", "Beograd", BrokerageTestData.Now));
        Assert.Throws<ArgumentException>(() => OpenProperty.Create(Guid.NewGuid(), Guid.Empty, "Stan", "Beograd", BrokerageTestData.Now));
    }
}
