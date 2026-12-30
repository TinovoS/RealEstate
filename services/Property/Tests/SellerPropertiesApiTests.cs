using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using RealEstate.Common.Authentication;
using RealEstate.Contracts.Events;

namespace Property.Tests;

/// <summary>The seller's endpoints over HTTP, with real tokens, in memory.</summary>
public sealed class SellerPropertiesApiTests : IDisposable
{
    private static readonly Guid OtherSellerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly PropertyApiFactory factory = new();
    private readonly HttpClient seller;

    public SellerPropertiesApiTests() => seller = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);

    public void Dispose() => factory.Dispose();

    // The body the frontend sends, with enums as text.
    private static JsonObject ApartmentBody() => new()
    {
        ["title"] = "Dvoiposoban stan na Vračaru",
        ["description"] = "Svetao stan blizu Hrama, renoviran 2023, odmah useljiv.",
        ["type"] = "Apartment",
        ["city"] = "Beograd",
        ["municipality"] = "Vračar",
        ["address"] = "Njegoševa 12",
        ["areaM2"] = 64.5,
        ["rooms"] = 2.5,
        ["floor"] = 3,
        ["totalFloors"] = 5,
        ["yearBuilt"] = 1965,
        ["heating"] = "District",
        ["condition"] = "Renovated",
        ["hasElevator"] = true,
        ["isRegistered"] = true,
        ["expectedPrice"] = 210000,
    };

    private async Task<JsonElement> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/properties", ApartmentBody());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task WithoutToken_Is401()
    {
        var response = await factory.CreateClient().GetAsync("/properties/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(RealEstateRoles.Buyer)]
    [InlineData(RealEstateRoles.Broker)]
    public async Task OtherRoles_Are403(string role)
    {
        var client = factory.CreateClientAs(Guid.NewGuid(), role);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/properties/mine")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/properties", ApartmentBody())).StatusCode);
        Assert.Empty(factory.Repository.Stored);
    }

    [Fact]
    public async Task Create_Returns201WithLocationAndEnumsAsText()
    {
        var response = await seller.PostAsJsonAsync("/properties", ApartmentBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal($"/properties/mine/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Draft", body.GetProperty("status").GetString());
        Assert.Equal("Apartment", body.GetProperty("type").GetString());
        Assert.Equal("District", body.GetProperty("heating").GetString());
        Assert.Equal("Njegoševa 12", body.GetProperty("address").GetString());
        Assert.Equal(210000m, body.GetProperty("expectedPrice").GetDecimal());
        Assert.False(body.TryGetProperty("sellerId", out _));
        Assert.Equal(PropertyTestData.SellerId, Assert.Single(factory.Repository.Stored).SellerId);
    }

    [Fact]
    public async Task Create_BrokenRules_Is400WithErrorsByField()
    {
        var body = ApartmentBody();
        body["title"] = "";
        body["rooms"] = 2.3;
        body.Remove("expectedPrice");

        var response = await seller.PostAsJsonAsync("/properties", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("ExpectedPrice", out _));
        Assert.Empty(factory.Repository.Stored);
    }

    [Fact]
    public async Task Create_BrokenDomainRules_Is400WithEveryField()
    {
        var body = ApartmentBody();
        body["title"] = "";
        body["rooms"] = 2.3;

        var response = await seller.PostAsJsonAsync("/properties", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ProblemAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Title", out _));
        Assert.True(errors.TryGetProperty("Rooms", out _));
    }

    [Fact]
    public async Task Create_UnknownType_Is400()
    {
        var body = ApartmentBody();
        body["type"] = "Castle";

        var response = await seller.PostAsJsonAsync("/properties", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Repository.Stored);
    }

    [Fact]
    public async Task ListMine_ShowsOnlyMine()
    {
        var mine = await CreateAsync(seller);
        await CreateAsync(factory.CreateClientAs(OtherSellerId, RealEstateRoles.Seller));

        var list = await seller.GetFromJsonAsync<JsonElement>("/properties/mine");

        var only = Assert.Single(list.EnumerateArray());
        Assert.Equal(mine.GetProperty("id").GetGuid(), only.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task GetMine_OtherSellersProperty_Is404ProblemDetails()
    {
        var theirs = await CreateAsync(factory.CreateClientAs(OtherSellerId, RealEstateRoles.Seller));

        var response = await seller.GetAsync($"/properties/mine/{theirs.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(404, (await ProblemAsync(response)).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Update_Draft_Returns200WithNewDetails()
    {
        var created = await CreateAsync(seller);
        var body = ApartmentBody();
        body["title"] = "Trosoban stan na Vračaru";
        body["rooms"] = 3;

        var response = await seller.PutAsJsonAsync($"/properties/{created.GetProperty("id").GetGuid()}", body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Trosoban stan na Vračaru", updated.GetProperty("title").GetString());
        Assert.Equal(3m, updated.GetProperty("rooms").GetDecimal());
    }

    [Fact]
    public async Task OpenForBrokers_Returns200AndPublishesTheEvent()
    {
        var created = await CreateAsync(seller);
        var id = created.GetProperty("id").GetGuid();

        var response = await seller.PostAsync($"/properties/{id}/open-for-brokers", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var opened = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("OpenForBrokers", opened.GetProperty("status").GetString());
        var published = Assert.IsType<PropertyOpenedForBrokers>(Assert.Single(factory.Events.Published));
        Assert.Equal(id, published.PropertyId);
    }

    [Fact]
    public async Task AfterOpening_UpdateDeleteAndOpenAgain_Are409()
    {
        var id = (await CreateAsync(seller)).GetProperty("id").GetGuid();
        await seller.PostAsync($"/properties/{id}/open-for-brokers", null);

        var update = await seller.PutAsJsonAsync($"/properties/{id}", ApartmentBody());
        var delete = await seller.DeleteAsync($"/properties/{id}");
        var openAgain = await seller.PostAsync($"/properties/{id}/open-for-brokers", null);

        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, openAgain.StatusCode);
        Assert.Equal(409, (await ProblemAsync(update)).GetProperty("status").GetInt32());
        Assert.Single(factory.Events.Published);
    }

    [Fact]
    public async Task Delete_Draft_Returns204AndRemovesIt()
    {
        var id = (await CreateAsync(seller)).GetProperty("id").GetGuid();

        var response = await seller.DeleteAsync($"/properties/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(factory.Repository.Stored);
        Assert.Equal(HttpStatusCode.NotFound, (await seller.GetAsync($"/properties/mine/{id}")).StatusCode);
    }

    [Fact]
    public async Task OtherSellersProperty_CannotBeChangedDeletedOrOpened()
    {
        var id = (await CreateAsync(factory.CreateClientAs(OtherSellerId, RealEstateRoles.Seller))).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await seller.PutAsJsonAsync($"/properties/{id}", ApartmentBody())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await seller.DeleteAsync($"/properties/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await seller.PostAsync($"/properties/{id}/open-for-brokers", null)).StatusCode);
        Assert.Single(factory.Repository.Stored);
        Assert.Empty(factory.Events.Published);
    }
}
