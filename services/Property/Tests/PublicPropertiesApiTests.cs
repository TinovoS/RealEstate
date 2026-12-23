using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Property.Core.Entities;
using Property.Core.Enums;
using RealEstate.Common.Authentication;

namespace Property.Tests;

/// <summary>The public list and detail, and the brokers' list, over HTTP.</summary>
public sealed class PublicPropertiesApiTests : IDisposable
{
    private readonly PropertyApiFactory factory = new();
    private readonly HttpClient guest;
    private readonly HttpClient broker;

    public PublicPropertiesApiTests()
    {
        guest = factory.CreateClient();
        broker = factory.CreateClientAs(PropertyTestData.BrokerId, RealEstateRoles.Broker);
    }

    public void Dispose() => factory.Dispose();

    private RealEstateProperty Seed(PropertyStatus status, PropertyDetails? details = null, decimal agreedPrice = 200_000m)
    {
        var property = PropertyFactory.InStatus(status, details, agreedPrice);
        factory.Repository.Seed(property);
        return property;
    }

    private static IEnumerable<Guid> Ids(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid());

    [Fact]
    public async Task List_WithoutToken_ShowsOnlyPublicStatuses()
    {
        var all = Enum.GetValues<PropertyStatus>().ToDictionary(status => status, status => Seed(status));

        var page = await guest.GetFromJsonAsync<JsonElement>("/properties");

        Assert.Equal(
            new[] { all[PropertyStatus.Represented].Id, all[PropertyStatus.Listed].Id, all[PropertyStatus.Sold].Id }.Order(),
            Ids(page).Order());
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, page.GetProperty("totalPages").GetInt32());
        Assert.Equal(20, page.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task List_FiltersFromTheQueryString()
    {
        var land = Seed(PropertyStatus.Listed, PropertyTestData.Land(), agreedPrice: 40_000m);
        Seed(PropertyStatus.Listed, PropertyTestData.Apartment(), agreedPrice: 200_000m);

        var page = await guest.GetFromJsonAsync<JsonElement>("/properties?type=Land&city=sremski%20karlovci&maxPrice=50000&sort=PriceLowToHigh");

        Assert.Equal([land.Id], Ids(page));
    }

    [Fact]
    public async Task List_CardHasPriceAndCoverImage()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Draft);
        var cover = property.AddImage(ImageFileType.Jpeg, 1000, PropertyTestData.Now);
        property.OpenForBrokers(PropertyTestData.Now);
        property.AssignBroker(PropertyTestData.BrokerId, 199_000m, PropertyTestData.Now);
        factory.Repository.Seed(property);

        var card = (await guest.GetFromJsonAsync<JsonElement>("/properties")).GetProperty("items")[0];

        Assert.Equal(199_000m, card.GetProperty("price").GetDecimal());
        Assert.Equal($"/properties/{property.Id}/images/{cover.Id}", card.GetProperty("coverImageUrl").GetString());
        Assert.Equal(1, card.GetProperty("imageCount").GetInt32());
        Assert.Equal("Represented", card.GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("minPrice=500&maxPrice=100")]
    [InlineData("type=Castle")]
    [InlineData("sort=Cheapest")]
    public async Task List_WrongQuery_Is400(string query)
    {
        var response = await guest.GetAsync($"/properties?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task BrokersList_ShowsOnlyOpenProperties()
    {
        var open = Seed(PropertyStatus.OpenForBrokers);
        Seed(PropertyStatus.Draft);
        Seed(PropertyStatus.Listed);

        var page = await broker.GetFromJsonAsync<JsonElement>("/properties/open-for-brokers");

        Assert.Equal([open.Id], Ids(page));
    }

    [Fact]
    public async Task BrokersList_IsOnlyForBrokers()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/properties/open-for-brokers")).StatusCode);
        var seller = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.GetAsync("/properties/open-for-brokers")).StatusCode);
    }

    [Theory]
    [InlineData(PropertyStatus.Draft, false, false, true)]
    [InlineData(PropertyStatus.OpenForBrokers, false, true, true)]
    [InlineData(PropertyStatus.Represented, true, true, true)]
    [InlineData(PropertyStatus.Listed, true, true, true)]
    [InlineData(PropertyStatus.Sold, true, true, true)]
    public async Task Detail_VisibleByStatus(PropertyStatus status, bool guestSees, bool brokerSees, bool ownerSees)
    {
        var property = Seed(status);
        var owner = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);
        var otherSeller = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Seller);

        async Task<bool> Sees(HttpClient client) => (await client.GetAsync($"/properties/{property.Id}")).StatusCode == HttpStatusCode.OK;

        Assert.Equal(guestSees, await Sees(guest));
        Assert.Equal(brokerSees, await Sees(broker));
        Assert.Equal(ownerSees, await Sees(owner));
        Assert.Equal(guestSees, await Sees(otherSeller));
    }

    [Fact]
    public async Task Detail_UnknownId_Is404ProblemDetails()
    {
        var response = await guest.GetAsync($"/properties/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Detail_HasThePublicFieldsAndTheBroker()
    {
        var property = Seed(PropertyStatus.Listed, agreedPrice: 205_000m);

        var detail = await guest.GetFromJsonAsync<JsonElement>($"/properties/{property.Id}");

        Assert.Equal("Dvoiposoban stan na Vračaru", detail.GetProperty("title").GetString());
        Assert.Equal("Vračar", detail.GetProperty("municipality").GetString());
        Assert.Equal(205_000m, detail.GetProperty("price").GetDecimal());
        Assert.Equal(PropertyTestData.BrokerId, detail.GetProperty("brokerId").GetGuid());
        Assert.Equal("District", detail.GetProperty("heating").GetString());
    }

    /// <summary>
    /// Ticket PR-5, "done when": no public answer has the seller's id or name, the exact address or the expected price.
    /// Checks every public answer, by field name and by value, so a new field with another name is caught too.
    /// </summary>
    [Fact]
    public async Task NoPublicAnswer_RevealsTheSellerTheAddressOrTheExpectedPrice()
    {
        var details = PropertyTestData.Apartment() with { Address = "Bulevar Kralja Aleksandra 73", ExpectedPrice = 212_345m };
        var listed = Seed(PropertyStatus.Listed, details);
        var open = Seed(PropertyStatus.OpenForBrokers, details);

        var answers = new[]
        {
            await guest.GetStringAsync("/properties"),
            await guest.GetStringAsync($"/properties/{listed.Id}"),
            await broker.GetStringAsync("/properties/open-for-brokers"),
            await broker.GetStringAsync($"/properties/{open.Id}"),
        };

        foreach (var answer in answers)
        {
            var lower = answer.ToLowerInvariant();
            Assert.DoesNotContain("sellerid", lower);
            Assert.DoesNotContain("\"address\"", lower);
            Assert.DoesNotContain("expectedprice", lower);
            Assert.DoesNotContain(PropertyTestData.SellerId.ToString(), lower);
            Assert.DoesNotContain("bulevar kralja aleksandra", lower); // ASCII only, so JSON escaping cannot hide it
            Assert.DoesNotContain("212345", lower);
            Assert.DoesNotContain("test seller", lower);
        }
    }

    [Fact]
    public async Task SellersOwnView_StillHasThePrivateFields()
    {
        var property = Seed(PropertyStatus.Listed);
        var owner = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);

        var mine = await owner.GetFromJsonAsync<JsonElement>($"/properties/mine/{property.Id}");

        Assert.Equal("Njegoševa 12", mine.GetProperty("address").GetString());
        Assert.Equal(210_000m, mine.GetProperty("expectedPrice").GetDecimal());
    }
}
