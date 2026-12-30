using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RealEstate.Common.Authentication;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Brokerage.Tests;

/// <summary><c>GET /brokerage/brokers/{id}/stats</c>: contracts, sales and conversion of a broker.</summary>
public sealed class BrokerStatsApiTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();
    private readonly Guid sellerId = Guid.NewGuid();
    private readonly Guid brokerId = Guid.NewGuid();
    private readonly HttpClient seller;
    private readonly HttpClient broker;

    public BrokerStatsApiTests()
    {
        seller = factory.CreateClientAs(sellerId, RealEstateRoles.Seller);
        broker = factory.CreateClientAs(brokerId, RealEstateRoles.Broker);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Stats_CountContractsAndSales()
    {
        var sold = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        var failed = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        await ConsumeAsync(new SaleCompleted { SaleId = Guid.NewGuid(), PropertyId = sold, SellerId = sellerId, BrokerId = brokerId, BuyerId = Guid.NewGuid() });
        await ConsumeAsync(new SaleFailed { PropertyId = failed, BrokerId = brokerId });

        var response = await seller.GetAsync($"/brokerage/brokers/{brokerId}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(brokerId, body.RootElement.GetProperty("brokerId").GetGuid());
        Assert.Equal(3, body.RootElement.GetProperty("contracts").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("sold").GetInt32());
        Assert.Equal(33.3m, body.RootElement.GetProperty("conversionPercent").GetDecimal());
    }

    [Fact]
    public async Task Stats_ForABrokerWithoutContracts_AreZero()
    {
        var response = await broker.GetAsync($"/brokerage/brokers/{Guid.NewGuid()}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, body.RootElement.GetProperty("contracts").GetInt32());
        Assert.Equal(0, body.RootElement.GetProperty("sold").GetInt32());
        Assert.Equal(0m, body.RootElement.GetProperty("conversionPercent").GetDecimal());
    }

    [Fact]
    public async Task Stats_CountOnlyThisBroker()
    {
        await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);
        await ContractTestFlow.SignAsync(factory, seller, sellerId, otherBroker);

        using var body = JsonDocument.Parse(await seller.GetStringAsync($"/brokerage/brokers/{brokerId}/stats"));

        Assert.Equal(1, body.RootElement.GetProperty("contracts").GetInt32());
    }

    [Fact]
    public async Task Stats_ForEverySignedInRole()
    {
        var buyer = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Buyer);

        Assert.Equal(HttpStatusCode.OK, (await buyer.GetAsync($"/brokerage/brokers/{brokerId}/stats")).StatusCode);
    }

    [Fact]
    public async Task Stats_WithoutToken_Returns401()
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/brokerage/brokers/{brokerId}/stats")).StatusCode);
    }

    [Fact]
    public async Task ContractOfTheSeller_ShowsTheSale()
    {
        var propertyId = await ContractTestFlow.SignAsync(factory, seller, sellerId, broker);
        await ConsumeAsync(new SaleCompleted { SaleId = Guid.NewGuid(), PropertyId = propertyId, SellerId = sellerId, BrokerId = brokerId, BuyerId = Guid.NewGuid() });

        using var body = JsonDocument.Parse(await seller.GetStringAsync("/contracts/mine"));

        Assert.Equal(BrokerageTestData.Now, body.RootElement[0].GetProperty("soldAt").GetDateTimeOffset());
        Assert.Equal(JsonValueKind.Null, body.RootElement[0].GetProperty("saleFailedAt").ValueKind);
    }

    private async Task ConsumeAsync<TEvent>(TEvent @event)
        where TEvent : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<TEvent>>().ConsumeAsync(@event, CancellationToken.None);
    }
}
