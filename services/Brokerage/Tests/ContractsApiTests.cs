using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RealEstate.Common.Authentication;
using RealEstate.Contracts.Events;

namespace Brokerage.Tests;

/// <summary><c>/contracts</c> over HTTP (BR-4): the broker confirms, the event goes out, both parties see the contract.</summary>
public sealed class ContractsApiTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();
    private readonly Guid sellerId = Guid.NewGuid();
    private readonly Guid brokerId = Guid.NewGuid();
    private readonly HttpClient seller;
    private readonly HttpClient broker;

    public ContractsApiTests()
    {
        seller = factory.CreateClientAs(sellerId, RealEstateRoles.Seller);
        broker = factory.CreateClientAs(brokerId, RealEstateRoles.Broker);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Sign_AcceptedOffer_Returns201_AndPublishesBrokerContractSigned()
    {
        var (propertyId, offerId) = await AcceptedOffer(185_000);

        var response = await broker.PostAsJsonAsync("/contracts", new { offerId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJson(response);
        var contract = body.RootElement;
        Assert.Equal($"/contracts/mine/{contract.GetProperty("id").GetGuid()}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(185_000m, contract.GetProperty("agreedPrice").GetDecimal());
        Assert.Equal("Stan na Vračaru", contract.GetProperty("propertyTitle").GetString());

        var signed = Assert.IsType<BrokerContractSigned>(Assert.Single(factory.Events.Published));
        Assert.Equal(propertyId, signed.PropertyId);
        Assert.Equal(sellerId, signed.SellerId);
        Assert.Equal("seller@test.local", signed.SellerEmail); // the seller's token, kept when the offer was accepted
        Assert.Equal(brokerId, signed.BrokerId);
        Assert.Equal("broker@test.local", signed.BrokerEmail); // the broker's token now
        Assert.Equal(185_000m, signed.AgreedPrice);
    }

    [Fact]
    public async Task Sign_Twice_Returns409_AndPublishesOnce()
    {
        var (_, offerId) = await AcceptedOffer(185_000);
        await broker.PostAsJsonAsync("/contracts", new { offerId });

        var again = await broker.PostAsJsonAsync("/contracts", new { offerId });

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Single(factory.Contracts.All);
        Assert.Single(factory.Events.Published);
    }

    [Fact]
    public async Task Sign_OfferNotAccepted_Returns409()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var offerId = await SendOffer(property.PropertyId, 185_000);

        var response = await broker.PostAsJsonAsync("/contracts", new { offerId });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(factory.Contracts.All);
        Assert.Empty(factory.Events.Published);
    }

    [Fact]
    public async Task Sign_AnotherBrokersOffer_Returns404()
    {
        var (_, offerId) = await AcceptedOffer(185_000);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);

        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.PostAsJsonAsync("/contracts", new { offerId })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.PostAsJsonAsync("/contracts", new { offerId = Guid.NewGuid() })).StatusCode);
    }

    [Fact]
    public async Task Sign_WithoutOfferId_Returns400()
    {
        var response = await broker.PostAsJsonAsync("/contracts", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await ReadJson(response);
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("OfferId", out _));
    }

    [Fact]
    public async Task Sign_AsSeller_Returns403_WithoutToken_Returns401()
    {
        var (_, offerId) = await AcceptedOffer(185_000);

        Assert.Equal(HttpStatusCode.Forbidden, (await seller.PostAsJsonAsync("/contracts", new { offerId })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync("/contracts", new { offerId })).StatusCode);
    }

    [Fact]
    public async Task Sign_RabbitMqDown_StillSigns()
    {
        var (_, offerId) = await AcceptedOffer(185_000);
        factory.Events.Fail = true;

        var response = await broker.PostAsJsonAsync("/contracts", new { offerId });

        // Publish after save, no outbox (team decision): the contract is kept and the error is logged.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Single(factory.Contracts.All);
    }

    [Fact]
    public async Task Mine_BothPartiesSeeTheContract_OthersDoNot()
    {
        var (_, offerId) = await AcceptedOffer(185_000);
        using var signed = await ReadJson(await broker.PostAsJsonAsync("/contracts", new { offerId }));
        var id = signed.RootElement.GetProperty("id").GetGuid();
        var stranger = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Seller);

        using var sellerList = await ReadJson(await seller.GetAsync("/contracts/mine"));
        using var brokerList = await ReadJson(await broker.GetAsync("/contracts/mine"));
        Assert.Equal(id, sellerList.RootElement[0].GetProperty("id").GetGuid());
        Assert.Equal("broker@test.local", sellerList.RootElement[0].GetProperty("brokerEmail").GetString());
        Assert.Equal(id, brokerList.RootElement[0].GetProperty("id").GetGuid());

        Assert.Equal(HttpStatusCode.OK, (await seller.GetAsync($"/contracts/mine/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/contracts/mine/{id}")).StatusCode);
        using var strangerList = await ReadJson(await stranger.GetAsync("/contracts/mine"));
        Assert.Equal(0, strangerList.RootElement.GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Buyer).GetAsync("/contracts/mine")).StatusCode);
    }

    private async Task<(Guid propertyId, Guid offerId)> AcceptedOffer(decimal amount)
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var offerId = await SendOffer(property.PropertyId, amount);
        var accepted = await seller.PostAsync($"/broker-offers/{offerId}/accept", null);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        return (property.PropertyId, offerId);
    }

    private async Task<Guid> SendOffer(Guid propertyId, decimal amount)
    {
        var response = await broker.PostAsJsonAsync("/broker-offers", new
        {
            propertyId,
            amount,
            message = "Prodajem slične stanove za mesec dana.",
            validUntil = factory.Clock.Now.AddDays(30),
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJson(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<JsonDocument> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
