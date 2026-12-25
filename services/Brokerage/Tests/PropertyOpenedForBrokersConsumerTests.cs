using Brokerage.Api.Consumers;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using RealEstate.Contracts.Events;

namespace Brokerage.Tests;

/// <summary>The whole service with an in-memory bus: the event goes in, the property ends up in the repository.</summary>
public sealed class PropertyOpenedForBrokersConsumerTests : IAsyncLifetime
{
    private readonly BrokerageApiFactory factory = new();

    private ITestHarness Harness => factory.Services.GetTestHarness();

    public async Task InitializeAsync() => await Harness.Start();

    public async Task DisposeAsync() => await factory.DisposeAsync();

    [Fact]
    public async Task Event_SavesTheProperty()
    {
        var opened = NewEvent();

        await Harness.Bus.Publish(opened);

        Assert.True(await Harness.GetConsumerHarness<PropertyOpenedForBrokersConsumer>().Consumed.Any<PropertyOpenedForBrokers>());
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

        await Harness.Bus.Publish(opened);
        await Harness.Bus.Publish(opened);

        var consumer = Harness.GetConsumerHarness<PropertyOpenedForBrokersConsumer>();
        await Harness.InactivityTask; // both deliveries handled
        Assert.Equal(2, consumer.Consumed.Select<PropertyOpenedForBrokers>().Count());
        Assert.False(await Harness.Published.Any<MassTransit.Fault<PropertyOpenedForBrokers>>());
        Assert.Single(factory.OpenProperties.All);
    }

    [Fact]
    public void Queue_IsNamedAfterTheServiceAndTheConsumer()
    {
        var formatter = factory.Services.GetRequiredService<MassTransit.IEndpointNameFormatter>();

        Assert.Equal("brokerage-property-opened-for-brokers", formatter.Consumer<PropertyOpenedForBrokersConsumer>());
    }

    private static PropertyOpenedForBrokers NewEvent() => new()
    {
        PropertyId = Guid.NewGuid(),
        SellerId = Guid.NewGuid(),
        Title = "Stan na Vračaru",
        City = "Beograd",
    };
}
