using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Brokerage.Core.Enums;
using RealEstate.Common.Authentication;

namespace Brokerage.Tests;

/// <summary>The seller's side: the offers for a property and choosing one, over HTTP.</summary>
public sealed class SellerOffersApiTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();
    private readonly Guid sellerId = Guid.NewGuid();
    private readonly HttpClient seller;

    public SellerOffersApiTests() => seller = factory.CreateClientAs(sellerId, RealEstateRoles.Seller);

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task List_WithoutToken_Returns401_AsBroker_Returns403()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"/broker-offers/property/{property.PropertyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Broker().GetAsync($"/broker-offers/property/{property.PropertyId}")).StatusCode);
    }

    [Fact]
    public async Task List_AnotherSellersProperty_Returns404()
    {
        var property = factory.OpenProperties.AddOpen(Guid.NewGuid());

        var response = await seller.GetAsync($"/broker-offers/property/{property.PropertyId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_ShowsActiveOffersFirst_HighestAmountFirst_WithTheBrokerName()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        await SendOffer(Broker(), property.PropertyId, 150_000);
        await SendOffer(Broker(), property.PropertyId, 190_000);
        var withdrawn = await SendOffer(Broker(), property.PropertyId, 250_000);
        await Broker(withdrawn.brokerId).PostAsync($"/broker-offers/{withdrawn.offerId}/withdraw", null);

        using var body = await ReadJson(await seller.GetAsync($"/broker-offers/property/{property.PropertyId}"));

        var root = body.RootElement;
        Assert.Equal(JsonValueKind.Null, root.GetProperty("chosenOfferId").ValueKind);
        var offers = root.GetProperty("offers").EnumerateArray().ToList();
        Assert.Equal([190_000m, 150_000m, 250_000m], offers.Select(o => o.GetProperty("amount").GetDecimal()));
        Assert.Equal(["Pending", "Pending", "Withdrawn"], offers.Select(o => o.GetProperty("status").GetString()));
        Assert.All(offers, o => Assert.Equal("Test Broker", o.GetProperty("brokerName").GetString()));
    }

    [Fact]
    public async Task Accept_ChoosesOne_RejectsTheOthers_AndClosesTheProperty()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var chosen = await SendOffer(Broker(), property.PropertyId, 180_000);
        var other = await SendOffer(Broker(), property.PropertyId, 200_000);

        var response = await seller.PostAsync($"/broker-offers/{chosen.offerId}/accept", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJson(response);
        Assert.Equal(chosen.offerId, body.RootElement.GetProperty("chosenOfferId").GetGuid());
        Assert.Equal(["Accepted", "Rejected"], body.RootElement.GetProperty("offers").EnumerateArray().Select(o => o.GetProperty("status").GetString()));
        Assert.Equal(BrokerOfferStatus.Accepted, factory.Offers.All.Single(o => o.Id == chosen.offerId).Status);
        Assert.Equal(BrokerOfferStatus.Rejected, factory.Offers.All.Single(o => o.Id == other.offerId).Status);
        Assert.Equal(chosen.offerId, property.ChosenOfferId);
        Assert.Equal("seller@test.local", property.SellerEmail); // from the seller's token, for the contract

        // No more offers, and the brokers see the outcome in their own lists.
        var late = await Broker().PostAsJsonAsync("/broker-offers", OfferBody(property.PropertyId, 210_000));
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        using var mine = await ReadJson(await Broker(other.brokerId).GetAsync("/broker-offers/mine"));
        Assert.Equal("Rejected", mine.RootElement[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Accept_Twice_Returns409()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var first = await SendOffer(Broker(), property.PropertyId, 180_000);
        var second = await SendOffer(Broker(), property.PropertyId, 200_000);
        await seller.PostAsync($"/broker-offers/{first.offerId}/accept", null);

        var again = await seller.PostAsync($"/broker-offers/{second.offerId}/accept", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(BrokerOfferStatus.Accepted, factory.Offers.All.Single(o => o.Id == first.offerId).Status);
    }

    [Fact]
    public async Task Accept_WithdrawnOrExpired_Returns409_AndChangesNothing()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var withdrawn = await SendOffer(Broker(), property.PropertyId, 180_000);
        await Broker(withdrawn.brokerId).PostAsync($"/broker-offers/{withdrawn.offerId}/withdraw", null);
        var expiring = await SendOffer(Broker(), property.PropertyId, 190_000, validDays: 1);
        factory.Clock.Now = BrokerageTestData.Now.AddDays(2);

        Assert.Equal(HttpStatusCode.Conflict, (await seller.PostAsync($"/broker-offers/{withdrawn.offerId}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await seller.PostAsync($"/broker-offers/{expiring.offerId}/accept", null)).StatusCode);
        Assert.True(property.IsAcceptingOffers);
    }

    [Fact]
    public async Task Accept_OfferForAnotherSellersProperty_Returns404()
    {
        var property = factory.OpenProperties.AddOpen(Guid.NewGuid());
        var offer = await SendOffer(Broker(), property.PropertyId, 180_000);

        Assert.Equal(HttpStatusCode.NotFound, (await seller.PostAsync($"/broker-offers/{offer.offerId}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await seller.PostAsync($"/broker-offers/{Guid.NewGuid()}/accept", null)).StatusCode);
        Assert.True(property.IsAcceptingOffers);
    }

    [Fact]
    public async Task Accept_AsBroker_Returns403()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var offer = await SendOffer(Broker(), property.PropertyId, 180_000);

        Assert.Equal(HttpStatusCode.Forbidden, (await Broker(offer.brokerId).PostAsync($"/broker-offers/{offer.offerId}/accept", null)).StatusCode);
    }

    [Fact]
    public async Task Withdraw_AfterBeingAccepted_Returns409()
    {
        var property = factory.OpenProperties.AddOpen(sellerId);
        var offer = await SendOffer(Broker(), property.PropertyId, 180_000);
        await seller.PostAsync($"/broker-offers/{offer.offerId}/accept", null);

        var response = await Broker(offer.brokerId).PostAsync($"/broker-offers/{offer.offerId}/withdraw", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private HttpClient Broker(Guid? brokerId = null) => factory.CreateClientAs(brokerId ?? Guid.NewGuid(), RealEstateRoles.Broker);

    private async Task<(Guid offerId, Guid brokerId)> SendOffer(HttpClient broker, Guid propertyId, decimal amount, int validDays = 30)
    {
        var response = await broker.PostAsJsonAsync("/broker-offers", OfferBody(propertyId, amount, validDays));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJson(response);
        var offerId = body.RootElement.GetProperty("id").GetGuid();
        return (offerId, factory.Offers.All.Single(o => o.Id == offerId).BrokerId);
    }

    private object OfferBody(Guid propertyId, decimal amount, int validDays = 30) => new
    {
        propertyId,
        amount,
        message = "Prodajem slične stanove za mesec dana.",
        validUntil = factory.Clock.Now.AddDays(validDays),
    };

    private static async Task<JsonDocument> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
