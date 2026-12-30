using Microsoft.Extensions.DependencyInjection;
using RealEstate.Common.Messaging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Brokerage.Tests;

/// <summary>The consumer of the whole service: the event goes in, the property ends up in the repository.</summary>
public sealed class PropertyOpenedForBrokersConsumerTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Event_SavesTheProperty()
    {
        var opened = NewEvent();

        await ConsumeAsync(opened);

        var property = Assert.Single(factory.OpenProperties.All);
        Assert.Equal(opened.PropertyId, property.PropertyId);
        Assert.Equal(opened.SellerId, property.SellerId);
        Assert.Equal("Stan na Vračaru", property.Title);
        Assert.Equal("Beograd", property.City);
        Assert.Equal(BrokerageTestData.Now, property.OpenedAt);
    }

    [Fact]
    public async Task SameEventTwice_SavesOnce_AndDoesNotFail()
    {
        var opened = NewEvent();

        await ConsumeAsync(opened);
        await ConsumeAsync(opened);

        Assert.Single(factory.OpenProperties.All);
    }

    [Fact]
    public void EveryEventForThisService_HasAConsumer()
    {
        var events = EventListeners.ByEvent.Where(pair => pair.Value.Contains("brokerage")).Select(pair => pair.Key);

        using var scope = factory.Services.CreateScope();
        Assert.All(events, type => Assert.NotNull(scope.ServiceProvider.GetService(typeof(IEventConsumer<>).MakeGenericType(type))));
    }

    private async Task ConsumeAsync(PropertyOpenedForBrokers @event)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<PropertyOpenedForBrokers>>().ConsumeAsync(@event, CancellationToken.None);
    }

    private static PropertyOpenedForBrokers NewEvent() => new()
    {
        PropertyId = Guid.NewGuid(),
        SellerId = Guid.NewGuid(),
        Title = "Stan na Vračaru",
        City = "Beograd",
    };
}
