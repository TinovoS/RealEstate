using Brokerage.Core.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using RealEstate.Common.Authentication;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Brokerage.Tests;

/// <summary>The sale events from Sales are recorded on the broker's contract.</summary>
public sealed class SaleOutcomeConsumerTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();
    private readonly Guid sellerId = Guid.NewGuid();
    private readonly Guid brokerId = Guid.NewGuid();
    private readonly HttpClient seller;
    private readonly HttpClient broker;

    public SaleOutcomeConsumerTests()
    {
        seller = factory.CreateClientAs(sellerId, RealEstateRoles.Seller);
        broker = factory.CreateClientAs(brokerId, RealEstateRoles.Broker);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task SaleCompleted_MarksTheContractSold()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        var sale = Completed(propertyId);
        factory.Clock.Now = BrokerageTestData.Now.AddDays(20);

        await ConsumeAsync(sale);

        var contract = Assert.Single(factory.Contracts.All);
        Assert.True(contract.IsSold);
        Assert.Equal(sale.SaleId, contract.SaleId);
        Assert.Equal(BrokerageTestData.Now.AddDays(20), contract.SoldAt);
    }

    [Fact]
    public async Task SaleCompleted_Twice_ChangesNothing()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        var sale = Completed(propertyId);
        await ConsumeAsync(sale);
        var soldAt = factory.Contracts.All[0].SoldAt;
        factory.Clock.Now = BrokerageTestData.Now.AddDays(1);

        await ConsumeAsync(sale);

        Assert.Equal(soldAt, factory.Contracts.All[0].SoldAt);
    }

    [Fact]
    public async Task SaleCompleted_WithAnotherSale_AfterTheSale_Fails()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        var first = Completed(propertyId);
        await ConsumeAsync(first);

        await Assert.ThrowsAsync<BrokerOfferConflictException>(() => ConsumeAsync(Completed(propertyId)));

        Assert.Equal(first.SaleId, factory.Contracts.All[0].SaleId);
    }

    [Fact]
    public async Task SaleCompleted_WithAnotherBrokerOrSeller_Fails()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);

        await Assert.ThrowsAsync<ContractNotFoundException>(() => ConsumeAsync(Completed(propertyId) with { BrokerId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ContractNotFoundException>(() => ConsumeAsync(Completed(propertyId) with { SellerId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ContractNotFoundException>(() => ConsumeAsync(Completed(Guid.NewGuid())));

        Assert.False(factory.Contracts.All[0].IsSold);
    }

    [Fact]
    public async Task SaleFailed_IsRecorded_AndALaterSaleStillCounts()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);

        await ConsumeAsync(Failed(propertyId, brokerId));
        await ConsumeAsync(Completed(propertyId));

        var contract = factory.Contracts.All[0];
        Assert.Equal(BrokerageTestData.Now, contract.SaleFailedAt);
        Assert.True(contract.IsSold);
    }

    [Fact]
    public async Task SaleFailed_Twice_KeepsTheFirstTime()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        await ConsumeAsync(Failed(propertyId, brokerId));
        factory.Clock.Now = BrokerageTestData.Now.AddDays(3);

        await ConsumeAsync(Failed(propertyId, brokerId));

        Assert.Equal(BrokerageTestData.Now, factory.Contracts.All[0].SaleFailedAt);
    }

    [Fact]
    public async Task SaleFailed_WithAnotherBroker_Fails()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);

        await Assert.ThrowsAsync<ContractNotFoundException>(() => ConsumeAsync(Failed(propertyId, Guid.NewGuid())));

        Assert.Null(factory.Contracts.All[0].SaleFailedAt);
    }

    [Fact]
    public async Task SaleFailed_AfterTheSale_Fails()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        await ConsumeAsync(Completed(propertyId));

        await Assert.ThrowsAsync<BrokerOfferConflictException>(() => ConsumeAsync(Failed(propertyId, brokerId)));

        Assert.Null(factory.Contracts.All[0].SaleFailedAt);
    }

    private async Task ConsumeAsync<TEvent>(TEvent @event)
        where TEvent : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<TEvent>>().ConsumeAsync(@event, CancellationToken.None);
    }

    private SaleCompleted Completed(Guid propertyId) => new()
    {
        SaleId = Guid.NewGuid(),
        PropertyId = propertyId,
        SellerId = sellerId,
        BrokerId = brokerId,
        BuyerId = Guid.NewGuid(),
    };

    private static SaleFailed Failed(Guid propertyId, Guid brokerId) => new()
    {
        PropertyId = propertyId,
        BrokerId = brokerId,
    };
}
