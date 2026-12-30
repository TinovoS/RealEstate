using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Property.Core.Entities;
using Property.Core.Enums;
using RealEstate.Common.Authentication;

namespace Property.Tests;

/// <summary>The cadastre endpoints over HTTP, and the badge in the public answers.</summary>
public sealed class PropertyCadastreApiTests : IDisposable
{
    private readonly PropertyApiFactory factory = new();
    private readonly HttpClient broker;
    private readonly HttpClient seller;

    public PropertyCadastreApiTests()
    {
        broker = factory.CreateClientAs(PropertyTestData.BrokerId, RealEstateRoles.Broker);
        seller = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Broker_RecordsTheCheck_AndTheSellerSeesIt()
    {
        var property = Seed(PropertyStatus.Represented);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var recorded = await ReadJson(response);
        Assert.Equal("Petar Petrović", recorded.RootElement.GetProperty("ownerName").GetString());
        Assert.True(recorded.RootElement.GetProperty("isVerified").GetBoolean());

        using var seen = await ReadJson(await seller.GetAsync($"/properties/{property.Id}/cadastre"));
        Assert.Equal("Hipoteka", seen.RootElement.GetProperty("encumbrances").GetString());
        Assert.Equal(JsonValueKind.Null, seen.RootElement.GetProperty("powerOfAttorneyUrl").ValueKind);
    }

    [Fact]
    public async Task NoCheckYet_Returns404()
    {
        var property = Seed(PropertyStatus.Represented);

        Assert.Equal(HttpStatusCode.NotFound, (await seller.GetAsync($"/properties/{property.Id}/cadastre")).StatusCode);
    }

    [Fact]
    public async Task OtherUsers_GetNothing()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody());
        var otherBroker = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);
        var otherSeller = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Seller);
        var buyer = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Buyer);

        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.GetAsync($"/properties/{property.Id}/cadastre")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherSeller.GetAsync($"/properties/{property.Id}/cadastre")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await buyer.GetAsync($"/properties/{property.Id}/cadastre")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherBroker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody())).StatusCode);
    }

    [Fact]
    public async Task WhileListed_Returns409()
    {
        var property = Seed(PropertyStatus.Listed);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task OwnerIsNotTheSeller_WithoutTheNote_Returns400ByField()
    {
        var property = Seed(PropertyStatus.Represented);

        var response = await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody(powerOfAttorneyNote: null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await ReadJson(response);
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("PowerOfAttorneyNote", out _));
    }

    [Fact]
    public async Task PowerOfAttorney_UploadedAsPdf_VerifiesTheProperty_AndOnlyTheTwoPartiesCanOpenIt()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody());
        Assert.False(await PublicBadge(property.Id));

        var upload = await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Pdf(), "punomocje.pdf"));

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        using var body = await ReadJson(upload);
        var url = body.RootElement.GetProperty("powerOfAttorneyUrl").GetString();
        Assert.Equal($"/properties/{property.Id}/cadastre/power-of-attorney", url);
        Assert.True(body.RootElement.GetProperty("isVerified").GetBoolean());
        Assert.True(await PublicBadge(property.Id));

        var download = await seller.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestImages.Pdf(), await download.Content.ReadAsByteArrayAsync());

        var stranger = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task PowerOfAttorney_ThatIsNotADocument_Returns400()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody());

        var response = await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Exe(), "punomocje.pdf"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Images.Files);
    }

    [Fact]
    public async Task ReplacingTheDocument_RemovesTheOldFile()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody());
        await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Pdf(), "punomocje.pdf"));

        await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Jpeg(), "punomocje.jpg"));

        Assert.Equal([$"{property.Id}/power-of-attorney.jpg"], factory.Images.Files.Keys);
    }

    [Fact]
    public async Task CorrectingToOwnerIsTheSeller_DeletesTheDocument()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody());
        await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Pdf(), "punomocje.pdf"));

        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", MatchingBody());

        Assert.Empty(factory.Images.Files);
    }

    [Fact]
    public async Task PublicAnswers_HaveOnlyTheBadge_NeverTheCheck()
    {
        var property = Seed(PropertyStatus.Represented);
        await broker.PutAsJsonAsync($"/properties/{property.Id}/cadastre", NotMatchingBody());
        await broker.PutAsync($"/properties/{property.Id}/cadastre/power-of-attorney", Form(TestImages.Pdf(), "punomocje.pdf"));

        var detail = await factory.CreateClient().GetStringAsync($"/properties/{property.Id}");
        var list = await factory.CreateClient().GetStringAsync("/properties");

        foreach (var json in new[] { detail, list })
        {
            Assert.Contains("\"cadastreVerified\":true", json);
            Assert.DoesNotContain("Jovan", json);
            Assert.DoesNotContain("punomoćje", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("power-of-attorney", json);
        }
    }

    private RealEstateProperty Seed(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);
        factory.Repository.Seed(property);
        return property;
    }

    private async Task<bool> PublicBadge(Guid propertyId)
    {
        using var body = JsonDocument.Parse(await factory.CreateClient().GetStringAsync($"/properties/{propertyId}"));
        return body.RootElement.GetProperty("cadastreVerified").GetBoolean();
    }

    private static object MatchingBody() => new
    {
        ownerName = "Petar Petrović",
        encumbrances = "Hipoteka",
        isRegisteredInCadastre = true,
        note = "List nepokretnosti 1234",
        ownerMatchesSeller = true,
    };

    private static object NotMatchingBody(string? powerOfAttorneyNote = "Vlasnik je otac prodavca; potrebno punomoćje.") => new
    {
        ownerName = "Jovan Petrović",
        isRegisteredInCadastre = true,
        ownerMatchesSeller = false,
        powerOfAttorneyNote,
    };

    private static MultipartFormDataContent Form(byte[] bytes, string fileName)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private static async Task<JsonDocument> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
