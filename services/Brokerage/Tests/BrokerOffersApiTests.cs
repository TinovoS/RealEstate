using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Brokerage.Core.Enums;
using RealEstate.Common.Authentication;

namespace Brokerage.Tests;

/// <summary><c>/broker-offers</c> over HTTP with real tokens, fake repositories and a fixed clock.</summary>
public sealed class BrokerOffersApiTests : IDisposable
{
    private readonly BrokerageApiFactory factory = new();
    private readonly Guid brokerId = Guid.NewGuid();
    private readonly HttpClient broker;

    public BrokerOffersApiTests() => broker = factory.CreateClientAs(brokerId, RealEstateRoles.Broker);

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/broker-offers", ValidBody(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(RealEstateRoles.Seller)]
    [InlineData(RealEstateRoles.Buyer)]
    public async Task Create_NotABroker_Returns403(string role)
    {
        var property = factory.OpenProperties.AddOpen();

        var response = await factory.CreateClientAs(Guid.NewGuid(), role).PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(factory.Offers.All);
    }

    [Fact]
    public async Task Create_Valid_Returns201_WithTheOffer()
    {
        var property = factory.OpenProperties.AddOpen(title: "Stan na Vračaru");

        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJson(response);
        var offer = body.RootElement;
        var id = offer.GetProperty("id").GetGuid();
        Assert.Equal($"/broker-offers/mine/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(property.PropertyId, offer.GetProperty("propertyId").GetGuid());
        Assert.Equal("Stan na Vračaru", offer.GetProperty("propertyTitle").GetString());
        Assert.Equal("Beograd", offer.GetProperty("propertyCity").GetString());
        Assert.Equal(180_000m, offer.GetProperty("amount").GetDecimal());
        Assert.Equal("Pending", offer.GetProperty("status").GetString());
        var saved = Assert.Single(factory.Offers.All);
        Assert.Equal(brokerId, saved.BrokerId);
        Assert.Equal("Test Broker", saved.BrokerName); // from the token's "name"
    }

    [Fact]
    public async Task Create_BrokenRules_Returns400_ByField()
    {
        var response = await broker.PostAsJsonAsync("/broker-offers", new { amount = -5, message = "kratko", validUntil = BrokerageTestData.Now.AddDays(-1) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await ReadJson(response);
        var errors = body.RootElement.GetProperty("errors");
        foreach (var field in new[] { "PropertyId", "Amount", "Message", "ValidUntil" })
        {
            Assert.True(errors.TryGetProperty(field, out _), $"no error for {field}");
        }
    }

    [Fact]
    public async Task Create_PropertyNotOpen_Returns404()
    {
        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_SecondActiveOffer_Returns409()
    {
        var property = factory.OpenProperties.AddOpen();
        await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(factory.Offers.All);
    }

    [Fact]
    public async Task Create_AfterTheSellerChoseABroker_Returns409()
    {
        var property = factory.OpenProperties.AddOpen();
        property.ChooseBroker(Guid.NewGuid(), "seller@test.local", BrokerageTestData.Now);

        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(factory.Offers.All);
    }

    [Fact]
    public async Task Create_TwoBrokers_SameProperty_BothAllowed()
    {
        var property = factory.OpenProperties.AddOpen();
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);

        Assert.Equal(HttpStatusCode.Created, (await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await otherBroker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId))).StatusCode);
    }

    [Fact]
    public async Task Create_AfterWithdraw_IsAllowed()
    {
        var property = factory.OpenProperties.AddOpen();
        var first = await CreateOffer(property.PropertyId);
        await broker.PostAsync($"/broker-offers/{first}/withdraw", null);

        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, factory.Offers.All.Count);
    }

    [Fact]
    public async Task Create_AfterTheOldOneExpired_IsAllowed_AndStoresExpired()
    {
        var property = factory.OpenProperties.AddOpen();
        var first = await CreateOffer(property.PropertyId);
        factory.Clock.Now = BrokerageTestData.Now.AddDays(31); // ValidBody is valid for 30 days

        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(property.PropertyId, factory.Clock.Now));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(BrokerOfferStatus.Expired, factory.Offers.All.Single(o => o.Id == first).Status);
    }

    [Fact]
    public async Task ListMine_ShowsOnlyMyOffers_NewestFirst_WithExpiry()
    {
        var a = factory.OpenProperties.AddOpen(title: "Prvi stan");
        var b = factory.OpenProperties.AddOpen(title: "Drugi stan");
        await CreateOffer(a.PropertyId);
        factory.Clock.Now = BrokerageTestData.Now.AddDays(1);
        await CreateOffer(b.PropertyId, validDays: 2);
        await factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker).PostAsJsonAsync("/broker-offers", ValidBody(a.PropertyId, factory.Clock.Now));
        factory.Clock.Now = BrokerageTestData.Now.AddDays(4); // the second one has expired by now

        using var body = await ReadJson(await broker.GetAsync("/broker-offers/mine"));

        var items = body.RootElement.EnumerateArray().ToList();
        Assert.Equal(["Drugi stan", "Prvi stan"], items.Select(i => i.GetProperty("propertyTitle").GetString()));
        Assert.Equal(["Expired", "Pending"], items.Select(i => i.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task GetMine_AnotherBrokersOffer_Returns404()
    {
        var property = factory.OpenProperties.AddOpen();
        var id = await CreateOffer(property.PropertyId);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);

        Assert.Equal(HttpStatusCode.OK, (await broker.GetAsync($"/broker-offers/mine/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.GetAsync($"/broker-offers/mine/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.PostAsync($"/broker-offers/{id}/withdraw", null)).StatusCode);
    }

    [Fact]
    public async Task Withdraw_Active_Returns200_ThenTwice_Returns409()
    {
        var property = factory.OpenProperties.AddOpen();
        var id = await CreateOffer(property.PropertyId);

        var first = await broker.PostAsync($"/broker-offers/{id}/withdraw", null);
        var second = await broker.PostAsync($"/broker-offers/{id}/withdraw", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var body = await ReadJson(first);
        Assert.Equal("Withdrawn", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    private async Task<Guid> CreateOffer(Guid propertyId, int validDays = 30)
    {
        var response = await broker.PostAsJsonAsync("/broker-offers", ValidBody(propertyId, factory.Clock.Now, validDays));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = await ReadJson(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static object ValidBody(Guid propertyId, DateTimeOffset? now = null, int validDays = 30) => new
    {
        propertyId,
        amount = 180_000,
        message = "Prodajem slične stanove za mesec dana.",
        validUntil = (now ?? BrokerageTestData.Now).AddDays(validDays),
    };

    private static async Task<JsonDocument> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
