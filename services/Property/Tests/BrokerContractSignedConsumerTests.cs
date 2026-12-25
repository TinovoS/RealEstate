using Microsoft.Extensions.DependencyInjection;
using Property.Core.Enums;
using Property.Core.Exceptions;
using RealEstate.Common.Messaging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Property.Tests;

/// <summary>The consumer of <see cref="BrokerContractSigned"/> moves the property to Represented.</summary>
public sealed class BrokerContractSignedConsumerTests : IDisposable
{
    private readonly PropertyApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Event_MakesThePropertyRepresented_WithTheBrokerAndTheAgreedPrice()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        factory.Repository.Seed(property);
        var brokerId = Guid.NewGuid();

        await ConsumeAsync(Signed(property.Id, property.SellerId, brokerId, 187_500m));

        Assert.Equal(PropertyStatus.Represented, property.Status);
        Assert.Equal(brokerId, property.RepresentingBrokerId);
        Assert.Equal(187_500m, property.AgreedPrice);
        Assert.Equal(PropertyTestData.Now, property.RepresentedAt);
    }

    [Fact]
    public async Task SameEventTwice_ChangesNothing_AndDoesNotFail()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        factory.Repository.Seed(property);
        var signed = Signed(property.Id, property.SellerId, Guid.NewGuid(), 187_500m);

        await ConsumeAsync(signed);
        await ConsumeAsync(signed);

        Assert.Equal(PropertyStatus.Represented, property.Status);
    }

    [Fact]
    public async Task UnknownProperty_Fails()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConsumeAsync(Signed(Guid.NewGuid(), PropertyTestData.SellerId, Guid.NewGuid(), 100_000m)));
    }

    [Fact]
    public async Task AnotherSeller_Fails_AndChangesNothing()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        factory.Repository.Seed(property);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConsumeAsync(Signed(property.Id, Guid.NewGuid(), Guid.NewGuid(), 100_000m)));

        Assert.Equal(PropertyStatus.OpenForBrokers, property.Status);
    }

    [Fact]
    public async Task DraftProperty_Fails()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Draft);
        factory.Repository.Seed(property);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() =>
            ConsumeAsync(Signed(property.Id, property.SellerId, Guid.NewGuid(), 100_000m)));

        Assert.Equal(PropertyStatus.Draft, property.Status);
    }

    [Fact]
    public void EveryEventForThisService_HasAConsumer()
    {
        var events = EventListeners.ByEvent.Where(pair => pair.Value.Contains("property")).Select(pair => pair.Key);

        using var scope = factory.Services.CreateScope();
        Assert.All(events, type => Assert.NotNull(scope.ServiceProvider.GetService(typeof(IEventConsumer<>).MakeGenericType(type))));
    }

    private async Task ConsumeAsync(BrokerContractSigned @event)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<BrokerContractSigned>>().ConsumeAsync(@event, CancellationToken.None);
    }

    private static BrokerContractSigned Signed(Guid propertyId, Guid sellerId, Guid brokerId, decimal agreedPrice) => new()
    {
        PropertyId = propertyId,
        SellerId = sellerId,
        SellerEmail = "seller@test.local",
        BrokerId = brokerId,
        BrokerEmail = "broker@test.local",
        AgreedPrice = agreedPrice,
    };
}
