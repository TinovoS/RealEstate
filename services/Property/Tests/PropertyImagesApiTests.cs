using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RealEstate.Common.Authentication;

namespace Property.Tests;

/// <summary>The image endpoints over HTTP: a real multipart upload, real tokens, files in memory.</summary>
public sealed class PropertyImagesApiTests : IDisposable
{
    private static readonly Guid OtherSellerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly PropertyApiFactory factory = new();
    private readonly HttpClient seller;
    private readonly Guid propertyId;

    public PropertyImagesApiTests()
    {
        seller = factory.CreateClientAs(PropertyTestData.SellerId, RealEstateRoles.Seller);
        var property = PropertyTestData.Draft();
        factory.Repository.Seed(property);
        propertyId = property.Id;
    }

    public void Dispose() => factory.Dispose();

    private static MultipartFormDataContent Form(byte[] bytes, string fileName = "photo.jpg", string contentType = "image/jpeg")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private async Task<JsonElement> UploadAsync(byte[] bytes)
    {
        var response = await seller.PostAsync($"/properties/{propertyId}/images", Form(bytes));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private void OpenForBrokers() => factory.Repository.Stored.Single(p => p.Id == propertyId).OpenForBrokers(PropertyTestData.Now);

    [Fact]
    public async Task Upload_Returns201WithLocationAndKeepsTheFile()
    {
        var jpeg = TestImages.Jpeg(4096);

        var response = await seller.PostAsync($"/properties/{propertyId}/images", Form(jpeg));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var image = await response.Content.ReadFromJsonAsync<JsonElement>();
        var url = image.GetProperty("url").GetString();
        Assert.Equal(url, response.Headers.Location?.OriginalString);
        Assert.True(image.GetProperty("isCover").GetBoolean());
        Assert.Equal(jpeg, Assert.Single(factory.Images.Files).Value);
    }

    [Fact]
    public async Task Upload_ExeRenamedToJpg_Is400()
    {
        var response = await seller.PostAsync($"/properties/{propertyId}/images", Form(TestImages.Exe(), "virus.jpg"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("virus.jpg", problem.GetProperty("errors").GetProperty("File")[0].GetString());
        Assert.Empty(factory.Images.Files);
    }

    [Fact]
    public async Task Upload_WithoutFile_Is400()
    {
        var response = await seller.PostAsync($"/properties/{propertyId}/images", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_OverTheRequestLimit_IsRejected()
    {
        var response = await seller.PostAsync($"/properties/{propertyId}/images", Form(TestImages.Jpeg(6 * 1024 * 1024)));

        Assert.False(response.IsSuccessStatusCode);
        Assert.Empty(factory.Images.Files);
    }

    [Fact]
    public async Task Upload_AsBuyer_Is403_AndToOtherSellersProperty_Is404()
    {
        var buyer = factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Buyer);
        var otherSeller = factory.CreateClientAs(OtherSellerId, RealEstateRoles.Seller);

        Assert.Equal(HttpStatusCode.Forbidden, (await buyer.PostAsync($"/properties/{propertyId}/images", Form(TestImages.Jpeg()))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherSeller.PostAsync($"/properties/{propertyId}/images", Form(TestImages.Jpeg()))).StatusCode);
        Assert.Empty(factory.Images.Files);
    }

    [Fact]
    public async Task Upload_AfterOpening_Is409()
    {
        OpenForBrokers();

        var response = await seller.PostAsync($"/properties/{propertyId}/images", Form(TestImages.Jpeg()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Get_OwnerGetsTheFileWithItsType()
    {
        var png = TestImages.Png();
        var url = (await UploadAsync(png)).GetProperty("url").GetString();

        var response = await seller.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(png, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Get_DraftImage_IsHiddenFromGuestsBrokersAndOtherSellers()
    {
        var url = (await UploadAsync(TestImages.Jpeg())).GetProperty("url").GetString();

        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClientAs(OtherSellerId, RealEstateRoles.Seller).GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Get_AfterOpening_BrokersSeeTheImageButGuestsDoNot()
    {
        var url = (await UploadAsync(TestImages.Jpeg())).GetProperty("url").GetString();
        OpenForBrokers();

        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClientAs(Guid.NewGuid(), RealEstateRoles.Broker).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task SellerView_ListsTheImages()
    {
        var first = await UploadAsync(TestImages.Jpeg());
        await UploadAsync(TestImages.Png());

        var property = await seller.GetFromJsonAsync<JsonElement>($"/properties/mine/{propertyId}");

        var images = property.GetProperty("images").EnumerateArray().ToList();
        Assert.Equal(2, images.Count);
        Assert.Equal(first.GetProperty("id").GetGuid(), images[0].GetProperty("id").GetGuid());
        Assert.True(images[0].GetProperty("isCover").GetBoolean());
    }

    [Fact]
    public async Task CoverAndOrder_CanBeChanged()
    {
        var a = (await UploadAsync(TestImages.Jpeg())).GetProperty("id").GetGuid();
        var b = (await UploadAsync(TestImages.Jpeg())).GetProperty("id").GetGuid();

        var cover = await seller.PostAsync($"/properties/{propertyId}/images/{b}/cover", null);
        var order = await seller.PutAsJsonAsync($"/properties/{propertyId}/images/order", new { imageIds = new[] { b, a } });

        Assert.Equal(HttpStatusCode.OK, cover.StatusCode);
        Assert.Equal(HttpStatusCode.OK, order.StatusCode);
        var gallery = (await order.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal([b, a], gallery.Select(image => image.GetProperty("id").GetGuid()));
        Assert.True(gallery[0].GetProperty("isCover").GetBoolean());
    }

    [Fact]
    public async Task Reorder_WithMissingIds_Is400()
    {
        var a = (await UploadAsync(TestImages.Jpeg())).GetProperty("id").GetGuid();
        await UploadAsync(TestImages.Jpeg());

        var response = await seller.PutAsJsonAsync($"/properties/{propertyId}/images/order", new { imageIds = new[] { a } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Returns204AndRemovesTheFile_UnknownImageIs404()
    {
        var id = (await UploadAsync(TestImages.Jpeg())).GetProperty("id").GetGuid();

        var deleted = await seller.DeleteAsync($"/properties/{propertyId}/images/{id}");
        var again = await seller.DeleteAsync($"/properties/{propertyId}/images/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Empty(factory.Images.Files);
    }
}
