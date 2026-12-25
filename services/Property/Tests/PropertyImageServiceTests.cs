using Microsoft.Extensions.Logging.Abstractions;
using Property.App.DTOs;
using Property.App.Services;
using Property.Core.Entities;
using Property.Core.Exceptions;

namespace Property.Tests;

/// <summary>Uploading, deleting and serving images in the App layer, with fake storage.</summary>
public sealed class PropertyImageServiceTests
{
    private static readonly Guid OtherSellerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly FakePropertyRepository repository = new();
    private readonly FakeImageStorage storage = new();
    private readonly PropertyImageService service;
    private readonly RealEstateProperty property = PropertyTestData.Draft();

    public PropertyImageServiceTests()
    {
        service = new PropertyImageService(
            repository, storage, new FixedTimeProvider(PropertyTestData.Now), NullLogger<PropertyImageService>.Instance);
        repository.Seed(property);
    }

    private Task<PropertyImageResponse> UploadAsync(byte[] bytes, Guid? sellerId = null) =>
        service.UploadAsync(sellerId ?? PropertyTestData.SellerId, property.Id, new ImageFile(new MemoryStream(bytes), "photo.jpg"), default);

    [Fact]
    public async Task Upload_SavesTheFileAndTheRow()
    {
        var jpeg = TestImages.Jpeg(2048);

        var image = await UploadAsync(jpeg);

        Assert.True(image.IsCover);
        Assert.Equal("image/jpeg", image.ContentType);
        Assert.Equal(2048, image.SizeBytes);
        Assert.Equal($"/properties/{property.Id}/images/{image.Id}", image.Url);
        Assert.Equal(jpeg, storage.Files[$"{property.Id}/{image.Id}.jpg"]);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task Upload_NotAnImage_IsRejectedAndNothingIsSaved()
    {
        var error = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => UploadAsync(TestImages.Exe()));

        Assert.Contains("photo.jpg", error.Errors["File"][0]);
        Assert.Empty(storage.Files);
        Assert.Empty(property.Images);
    }

    [Fact]
    public async Task Upload_TooLarge_IsRejectedAndNothingIsSaved()
    {
        await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            UploadAsync(TestImages.Jpeg((int)ImageFileRules.MaxSizeBytes + 1)));

        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Upload_OtherSellersProperty_IsNotFound()
    {
        await Assert.ThrowsAsync<PropertyNotFoundException>(() => UploadAsync(TestImages.Jpeg(), OtherSellerId));

        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Upload_DatabaseFails_RemovesTheFileAgain()
    {
        repository.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => UploadAsync(TestImages.Png()));

        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Delete_RemovesTheFile()
    {
        var image = await UploadAsync(TestImages.Jpeg());

        await service.DeleteAsync(PropertyTestData.SellerId, property.Id, image.Id, default);

        Assert.Empty(storage.Files);
        Assert.Empty(property.Images);
    }

    [Fact]
    public async Task Open_OwnerSeesTheDraftImage()
    {
        var jpeg = TestImages.Jpeg();
        var image = await UploadAsync(jpeg);

        var (content, contentType) = await service.OpenAsync(property.Id, image.Id, PropertyTestData.SellerId, isBroker: false, default);

        using var read = new MemoryStream();
        await content.CopyToAsync(read);
        Assert.Equal(jpeg, read.ToArray());
        Assert.Equal("image/jpeg", contentType);
    }

    [Fact]
    public async Task Open_GuestAndBroker_CannotSeeADraftImage()
    {
        var image = await UploadAsync(TestImages.Jpeg());

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.OpenAsync(property.Id, image.Id, null, isBroker: false, default));
        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.OpenAsync(property.Id, image.Id, PropertyTestData.BrokerId, isBroker: true, default));
    }

    [Fact]
    public async Task Open_MissingFile_IsNotFound()
    {
        var image = await UploadAsync(TestImages.Jpeg());
        await storage.DeleteAsync($"{property.Id}/{image.Id}.jpg", default);

        await Assert.ThrowsAsync<PropertyImageNotFoundException>(() =>
            service.OpenAsync(property.Id, image.Id, PropertyTestData.SellerId, isBroker: false, default));
    }

    [Fact]
    public async Task DeletingTheProperty_DeletesItsFiles()
    {
        await UploadAsync(TestImages.Jpeg());
        await UploadAsync(TestImages.Png());
        var sellerService = new SellerPropertyService(
            repository, new FakeEventPublisher(), storage, new FixedTimeProvider(PropertyTestData.Now), NullLogger<SellerPropertyService>.Instance);

        await sellerService.DeleteAsync(PropertyTestData.SellerId, property.Id, default);

        Assert.Empty(storage.Files);
        Assert.Empty(repository.Stored);
    }
}
