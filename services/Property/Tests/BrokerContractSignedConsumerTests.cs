using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Property.Api.Consumers;
using Property.Core.Enums;
using RealEstate.Contracts.Events;

namespace Property.Tests;

/// <summary>PR-6: <see cref="BrokerContractSigned"/> through an in-memory bus moves the property to Represented.</summary>
public sealed class BrokerContractSignedConsumerTests : IAsyncLifetime
{
    private readonly PropertyApiFactory factory = new();

    private ITestHarness Harness => factory.Services.GetTestHarness();

    public async Task InitializeAsync() => await Harness.Start();

    public async Task DisposeAsync() => await factory.DisposeAsync();

    [Fact]
    public async Task Event_MakesThePropertyRepresented_WithTheBrokerAndTheAgreedPrice()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        factory.Repository.Seed(property);
        var brokerId = Guid.NewGuid();

        await Harness.Bus.Publish(Signed(property.Id, property.SellerId, brokerId, 187_500m));

        Assert.True(await Harness.GetConsumerHarness<BrokerContractSignedConsumer>().Consumed.Any<BrokerContractSigned>());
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

        await Harness.Bus.Publish(signed);
        await Harness.Bus.Publish(signed);
        await Harness.InactivityTask;

        Assert.Equal(2, Harness.GetConsumerHarness<BrokerContractSignedConsumer>().Consumed.Select<BrokerContractSigned>().Count());
        Assert.False(await Harness.Published.Any<Fault<BrokerContractSigned>>());
        Assert.Equal(PropertyStatus.Represented, property.Status);
    }

    [Fact]
    public async Task UnknownProperty_Faults()
    {
        await Harness.Bus.Publish(Signed(Guid.NewGuid(), PropertyTestData.SellerId, Guid.NewGuid(), 100_000m));

        Assert.True(await Harness.Published.Any<Fault<BrokerContractSigned>>());
    }

    [Fact]
    public async Task AnotherSeller_Faults_AndChangesNothing()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        factory.Repository.Seed(property);

        await Harness.Bus.Publish(Signed(property.Id, Guid.NewGuid(), Guid.NewGuid(), 100_000m));

        Assert.True(await Harness.Published.Any<Fault<BrokerContractSigned>>());
        Assert.Equal(PropertyStatus.OpenForBrokers, property.Status);
    }

    [Fact]
    public async Task DraftProperty_Faults()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Draft);
        factory.Repository.Seed(property);

        await Harness.Bus.Publish(Signed(property.Id, property.SellerId, Guid.NewGuid(), 100_000m));

        // After the retries the message would wait in property-broker-contract-signed_error for someone to look at it.
        Assert.True(await Harness.Published.Any<Fault<BrokerContractSigned>>());
        Assert.Equal(PropertyStatus.Draft, property.Status);
    }

    [Fact]
    public void Queue_IsNamedAfterTheServiceAndTheConsumer()
    {
        var formatter = factory.Services.GetRequiredService<IEndpointNameFormatter>();

        Assert.Equal("property-broker-contract-signed", formatter.Consumer<BrokerContractSignedConsumer>());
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
