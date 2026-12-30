using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Property.Core.Enums;
using RealEstate.Common.Authentication;

namespace Property.Tests;

/// <summary>The broker's listing over HTTP: the broker runs the listing from Represented on, the seller only sees it.</summary>
public sealed class BrokerPropertiesApiTests : IDisposable
{
    private readonly PropertyApiFactory factory = new();
    private readonly HttpClient broker;
    private readonly HttpClient seller;

    public BrokerPropertiesApiTests()
    {
        broker = factory.CreateClientAs(PropertyTestData.BrokerId, RealEstateRoles.Broker);
        seller = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Represented_ListsOnlyMyProperties_WithoutTheSellersPrivateFields()
    {
        var mine = Seed(PropertyStatus.Represented);
        Seed(PropertyStatus.OpenForBrokers);

        var response = await broker.GetAsync("/properties/represented");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(json);
        var item = Assert.Single(body.RootElement.EnumerateArray());
        Assert.Equal(mine.Id, item.GetProperty("id").GetGuid());
        Assert.Equal("Njegoševa 12", item.GetProperty("address").GetString());
        Assert.Equal(200_000m, item.GetProperty("agreedPrice").GetDecimal());
        Assert.True(item.GetProperty("canEdit").GetBoolean());
        Assert.False(item.TryGetProperty("expectedPrice", out _));
        Assert.False(item.TryGetProperty("sellerId", out _));
        Assert.DoesNotContain("210000", json); // the seller's expected price, under any name
        Assert.DoesNotContain(PropertyTestData.SellerId.ToString(), json);
    }

    [Fact]
    public async Task Represented_AnotherBrokersProperty_Returns404_AndSellerGets403()
    {
        var property = Seed(PropertyStatus.Represented);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);

        Assert.Equal(HttpStatusCode.OK, (await broker.GetAsync($"/properties/represented/{property.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.GetAsync($"/properties/represented/{property.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.GetAsync("/properties/represented")).StatusCode);
    }

    [Fact]
    public async Task UpdateListing_ChangesTheDetails_KeepsTheExpectedPrice()
    {
        var property = Seed(PropertyStatus.Represented);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/listing", Body("Stan sa novim opisom od brokera", expectedPrice: 1));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Stan sa novim opisom od brokera", property.Title);
        Assert.Equal(210_000m, property.ExpectedPrice);
    }

    [Fact]
    public async Task UpdateListing_WithoutExpectedPrice_Works()
    {
        var property = Seed(PropertyStatus.Represented);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/listing", Body("Stan bez cene u formi", expectedPrice: null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(210_000m, property.ExpectedPrice);
    }

    [Fact]
    public async Task UpdateListing_BrokenRules_Returns400_ByField()
    {
        var property = Seed(PropertyStatus.Represented);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/listing", Body(""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("Title", out _));
    }

    [Fact]
    public async Task UpdateListing_WhileListed_Returns409_AnotherBroker_Returns404()
    {
        var listed = Seed(PropertyStatus.Listed);
        var represented = Seed(PropertyStatus.Represented);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);

        Assert.Equal(HttpStatusCode.Conflict, (await broker.PutAsJsonAsync($"/properties/{listed.Id}/listing", Body("Pokušaj tokom aukcije"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.PutAsJsonAsync($"/properties/{represented.Id}/listing", Body("Tuđi oglas ne može"))).StatusCode);
    }

    [Fact]
    public async Task Seller_CannotChangeARepresentedProperty_ButStillSeesIt()
    {
        var property = Seed(PropertyStatus.Represented);

        var update = await seller.PutAsJsonAsync($"/properties/{property.Id}", Body("Prodavac menja posle ugovora", expectedPrice: 250_000));
        var upload = await seller.PostAsync($"/properties/{property.Id}/images", Form(TestImages.Jpeg()));
        var view = await seller.GetAsync($"/properties/mine/{property.Id}");

        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, upload.StatusCode);
        Assert.Equal(HttpStatusCode.OK, view.StatusCode);
        Assert.Empty(property.Images);
    }

    [Fact]
    public async Task Broker_ManagesTheImages_WhileRepresented()
    {
        var property = Seed(PropertyStatus.Represented);

        var first = await broker.PostAsync($"/properties/{property.Id}/images", Form(TestImages.Jpeg()));
        var second = await broker.PostAsync($"/properties/{property.Id}/images", Form(TestImages.Png(), "b.png", "image/png"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var secondId = JsonDocument.Parse(await second.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await broker.PostAsync($"/properties/{property.Id}/images/{secondId}/cover", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await broker.DeleteAsync($"/properties/{property.Id}/images/{secondId}")).StatusCode);
        Assert.Single(property.Images);
    }

    [Fact]
    public async Task Broker_CannotTouchImagesOfOthers()
    {
        var notMine = Seed(PropertyStatus.Represented);
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);
        var open = Seed(PropertyStatus.OpenForBrokers);

        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.PostAsync($"/properties/{notMine.Id}/images", Form(TestImages.Jpeg()))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.PostAsync($"/properties/{open.Id}/images", Form(TestImages.Jpeg()))).StatusCode);
    }

    private Core.Entities.RealEstateProperty Seed(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);
        factory.Repository.Seed(property);
        return property;
    }

    private static object Body(string title, decimal? expectedPrice = 210_000) => new
    {
        title,
        description = "Svetao stan blizu Hrama, renoviran 2023, odmah useljiv.",
        type = "Apartment",
        city = "Beograd",
        municipality = "Vračar",
        address = "Njegoševa 12",
        areaM2 = 64.5,
        rooms = 2.5,
        floor = 3,
        totalFloors = 5,
        yearBuilt = 1965,
        heating = "District",
        condition = "Renovated",
        hasElevator = true,
        isRegistered = true,
        expectedPrice,
    };

    private static MultipartFormDataContent Form(byte[] bytes, string fileName = "photo.jpg", string contentType = "image/jpeg")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }
}
