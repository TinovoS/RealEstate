using Microsoft.Extensions.DependencyInjection;
using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Property.Tests;

/// <summary>The auction and sale events from Sales move the property through Listed, Sold and back to Represented.</summary>
public sealed class SaleEventsConsumerTests : IDisposable
{
    private readonly PropertyApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task AuctionOpened_ListsARepresentedProperty()
    {
        var property = Seed(PropertyStatus.Represented);

        await ConsumeAsync(Opened(property.Id));

        Assert.Equal(PropertyStatus.Listed, property.Status);
        Assert.Equal(PropertyTestData.Now, property.ListedAt);
    }

    [Fact]
    public async Task AuctionOpened_Twice_ChangesNothing()
    {
        var property = Seed(PropertyStatus.Represented);
        var opened = Opened(property.Id);

        await ConsumeAsync(opened);
        await ConsumeAsync(opened);

        Assert.Equal(PropertyStatus.Listed, property.Status);
    }

    [Fact]
    public async Task AuctionOpened_ForUnknownProperty_Fails()
    {
        await Assert.ThrowsAsync<PropertyNotFoundException>(() => ConsumeAsync(Opened(Guid.NewGuid())));
    }

    [Fact]
    public async Task AuctionOpened_ForAPropertyWithoutBroker_Fails_AndChangesNothing()
    {
        var property = Seed(PropertyStatus.OpenForBrokers);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() => ConsumeAsync(Opened(property.Id)));

        Assert.Equal(PropertyStatus.OpenForBrokers, property.Status);
    }

    [Fact]
    public async Task SaleCompleted_MarksAListedPropertySold()
    {
        var property = Seed(PropertyStatus.Listed);

        await ConsumeAsync(Completed(property));

        Assert.Equal(PropertyStatus.Sold, property.Status);
        Assert.Equal(PropertyTestData.Now, property.SoldAt);
    }

    [Fact]
    public async Task SaleCompleted_Twice_ChangesNothing()
    {
        var property = Seed(PropertyStatus.Listed);
        var completed = Completed(property);

        await ConsumeAsync(completed);
        await ConsumeAsync(completed);

        Assert.Equal(PropertyStatus.Sold, property.Status);
    }

    [Fact]
    public async Task SaleCompleted_WithAnotherBroker_Fails_AndChangesNothing()
    {
        var property = Seed(PropertyStatus.Listed);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            ConsumeAsync(Completed(property, brokerId: Guid.NewGuid())));

        Assert.Equal(PropertyStatus.Listed, property.Status);
    }

    [Fact]
    public async Task SaleCompleted_WithAnotherSeller_Fails_AndChangesNothing()
    {
        var property = Seed(PropertyStatus.Listed);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            ConsumeAsync(Completed(property, sellerId: Guid.NewGuid())));

        Assert.Equal(PropertyStatus.Listed, property.Status);
    }

    [Fact]
    public async Task SaleCompleted_ForAPropertyThatIsNotListed_Fails()
    {
        var property = Seed(PropertyStatus.Represented);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() => ConsumeAsync(Completed(property)));

        Assert.Equal(PropertyStatus.Represented, property.Status);
    }

    [Fact]
    public async Task SaleFailed_ReturnsTheListedPropertyToTheBroker()
    {
        var property = Seed(PropertyStatus.Listed);

        await ConsumeAsync(Failed(property.Id, PropertyTestData.BrokerId));

        Assert.Equal(PropertyStatus.Represented, property.Status);
        Assert.True(property.CanBeEditedBy(PropertyTestData.BrokerId));
    }

    [Fact]
    public async Task SaleFailed_Twice_ChangesNothing()
    {
        var property = Seed(PropertyStatus.Listed);
        var failed = Failed(property.Id, PropertyTestData.BrokerId);

        await ConsumeAsync(failed);
        await ConsumeAsync(failed);

        Assert.Equal(PropertyStatus.Represented, property.Status);
    }

    [Fact]
    public async Task SaleFailed_WithAnotherBroker_Fails_AndChangesNothing()
    {
        var property = Seed(PropertyStatus.Listed);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() => ConsumeAsync(Failed(property.Id, Guid.NewGuid())));

        Assert.Equal(PropertyStatus.Listed, property.Status);
    }

    [Fact]
    public async Task SaleFailed_ForASoldProperty_Fails()
    {
        var property = Seed(PropertyStatus.Sold);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() =>
            ConsumeAsync(Failed(property.Id, PropertyTestData.BrokerId)));

        Assert.Equal(PropertyStatus.Sold, property.Status);
    }

    [Fact]
    public async Task FailedSale_ThenNewAuction_ListsThePropertyAgain()
    {
        var property = Seed(PropertyStatus.Listed);

        await ConsumeAsync(Failed(property.Id, PropertyTestData.BrokerId));
        await ConsumeAsync(Opened(property.Id));

        Assert.Equal(PropertyStatus.Listed, property.Status);
    }

    private RealEstateProperty Seed(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);
        factory.Repository.Seed(property);
        return property;
    }

    private async Task ConsumeAsync<TEvent>(TEvent @event)
        where TEvent : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<TEvent>>().ConsumeAsync(@event, CancellationToken.None);
    }

    private static AuctionOpened Opened(Guid propertyId) => new()
    {
        PropertyId = propertyId,
        AuctionId = Guid.NewGuid(),
        EndsAt = PropertyTestData.Now.AddDays(7),
    };

    private static SaleCompleted Completed(RealEstateProperty property, Guid? sellerId = null, Guid? brokerId = null) => new()
    {
        SaleId = Guid.NewGuid(),
        PropertyId = property.Id,
        SellerId = sellerId ?? property.SellerId,
        BrokerId = brokerId ?? PropertyTestData.BrokerId,
        BuyerId = Guid.NewGuid(),
    };

    private static SaleFailed Failed(Guid propertyId, Guid brokerId) => new()
    {
        PropertyId = propertyId,
        BrokerId = brokerId,
    };
}
