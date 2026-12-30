using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.Tests;

/// <summary>The image rules in the domain: file type, limits, cover, order and who may see a property.</summary>
public sealed class PropertyImageRulesTests
{
    private static readonly DateTimeOffset Later = PropertyTestData.Now.AddMinutes(1);

    [Fact]
    public void DetectType_ReadsTheFirstBytes()
    {
        Assert.Equal(ImageFileType.Jpeg, ImageFileRules.DetectType(TestImages.Jpeg()));
        Assert.Equal(ImageFileType.Png, ImageFileRules.DetectType(TestImages.Png()));
        Assert.Null(ImageFileRules.DetectType(TestImages.Exe()));
        Assert.Null(ImageFileRules.DetectType([]));
        Assert.Null(ImageFileRules.DetectType("GIF89a"u8));
    }

    [Fact]
    public void FirstImage_IsTheCover_AndTheNextGoAtTheEnd()
    {
        var property = PropertyTestData.Draft();

        var first = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var second = property.AddImage(ImageFileType.Png, 2000, Later);

        Assert.True(first.IsCover);
        Assert.False(second.IsCover);
        Assert.Equal([first.Id, second.Id], property.Images.Select(image => image.Id));
        Assert.Equal([0, 1], property.Images.Select(image => image.SortOrder));
        Assert.Equal($"{property.Id}/{second.Id}.png", second.StorageKey);
        Assert.Equal("image/png", second.ContentType);
        Assert.Equal(Later, property.UpdatedAt);
    }

    [Fact]
    public void EleventhImage_IsRejected()
    {
        var property = PropertyTestData.Draft();
        for (var i = 0; i < ImageFileRules.MaxImagesPerProperty; i++)
        {
            property.AddImage(ImageFileType.Jpeg, 1000, Later);
        }

        var error = Assert.Throws<BusinessRuleViolationException>(() => property.AddImage(ImageFileType.Jpeg, 1000, Later));

        Assert.Contains("File", error.Errors.Keys);
        Assert.Equal(ImageFileRules.MaxImagesPerProperty, property.Images.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ImageFileRules.MaxSizeBytes + 1)]
    public void WrongSize_IsRejected(long size)
    {
        var property = PropertyTestData.Draft();

        Assert.Throws<BusinessRuleViolationException>(() => property.AddImage(ImageFileType.Jpeg, size, Later));
        Assert.Empty(property.Images);
    }

    [Fact]
    public void FiveMegabytes_IsAllowed()
    {
        var property = PropertyTestData.Draft();

        property.AddImage(ImageFileType.Jpeg, ImageFileRules.MaxSizeBytes, Later);

        Assert.Single(property.Images);
    }

    [Fact]
    public void AfterOpening_ImagesCannotChange()
    {
        var property = PropertyTestData.Draft();
        var image = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        property.OpenForBrokers(Later);

        Assert.Throws<PropertyStatusConflictException>(() => property.AddImage(ImageFileType.Jpeg, 1000, Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.RemoveImage(image.Id, Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.SetCoverImage(image.Id, Later));
        Assert.Throws<PropertyStatusConflictException>(() => property.ReorderImages([image.Id], Later));
    }

    [Fact]
    public void RemovingTheCover_MakesTheFirstRemainingImageTheCover()
    {
        var property = PropertyTestData.Draft();
        var cover = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var second = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var third = property.AddImage(ImageFileType.Jpeg, 1000, Later);

        var removed = property.RemoveImage(cover.Id, Later);

        Assert.Same(cover, removed);
        Assert.Equal([second.Id, third.Id], property.Images.Select(image => image.Id));
        Assert.Equal([0, 1], property.Images.Select(image => image.SortOrder));
        Assert.True(second.IsCover);
        Assert.False(third.IsCover);
    }

    [Fact]
    public void RemovingTheLastImage_LeavesNoCover()
    {
        var property = PropertyTestData.Draft();
        var only = property.AddImage(ImageFileType.Jpeg, 1000, Later);

        property.RemoveImage(only.Id, Later);

        Assert.Empty(property.Images);
    }

    [Fact]
    public void UnknownImage_IsNotFound()
    {
        var property = PropertyTestData.Draft();

        Assert.Throws<PropertyImageNotFoundException>(() => property.RemoveImage(Guid.NewGuid(), Later));
        Assert.Throws<PropertyImageNotFoundException>(() => property.SetCoverImage(Guid.NewGuid(), Later));
    }

    [Fact]
    public void SetCover_LeavesExactlyOneCover()
    {
        var property = PropertyTestData.Draft();
        property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var second = property.AddImage(ImageFileType.Jpeg, 1000, Later);

        property.SetCoverImage(second.Id, Later);

        Assert.Equal(second.Id, Assert.Single(property.Images, image => image.IsCover).Id);
    }

    [Fact]
    public void Reorder_PutsTheImagesInTheGivenOrder()
    {
        var property = PropertyTestData.Draft();
        var a = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var b = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var c = property.AddImage(ImageFileType.Jpeg, 1000, Later);

        property.ReorderImages([c.Id, a.Id, b.Id], Later);

        Assert.Equal([c.Id, a.Id, b.Id], property.Images.Select(image => image.Id));
        Assert.True(a.IsCover);
    }

    [Fact]
    public void Reorder_MissingDuplicateOrUnknownIds_AreRejected()
    {
        var property = PropertyTestData.Draft();
        var a = property.AddImage(ImageFileType.Jpeg, 1000, Later);
        var b = property.AddImage(ImageFileType.Jpeg, 1000, Later);

        Assert.Throws<BusinessRuleViolationException>(() => property.ReorderImages([a.Id], Later));
        Assert.Throws<BusinessRuleViolationException>(() => property.ReorderImages([a.Id, a.Id], Later));
        Assert.Throws<BusinessRuleViolationException>(() => property.ReorderImages([a.Id, Guid.NewGuid()], Later));
        Assert.Equal([a.Id, b.Id], property.Images.Select(image => image.Id));
    }

    [Fact]
    public void Draft_IsSeenOnlyByItsSeller()
    {
        var property = PropertyTestData.Draft();

        Assert.True(property.CanBeViewedBy(PropertyTestData.SellerId, isBroker: false));
        Assert.False(property.CanBeViewedBy(null, isBroker: false));
        Assert.False(property.CanBeViewedBy(Guid.NewGuid(), isBroker: false));
        Assert.False(property.CanBeViewedBy(PropertyTestData.BrokerId, isBroker: true));
    }

    [Fact]
    public void OpenForBrokers_IsSeenByItsSellerAndBrokers()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);

        Assert.True(property.CanBeViewedBy(PropertyTestData.SellerId, isBroker: false));
        Assert.True(property.CanBeViewedBy(PropertyTestData.BrokerId, isBroker: true));
        Assert.False(property.CanBeViewedBy(null, isBroker: false));
        Assert.False(property.CanBeViewedBy(Guid.NewGuid(), isBroker: false));
    }

    [Fact]
    public void Represented_IsSeenByEveryone()
    {
        var property = PropertyTestData.Draft();
        property.OpenForBrokers(Later);
        property.AssignBroker(PropertyTestData.BrokerId, 200_000m, Later);

        Assert.True(property.CanBeViewedBy(null, isBroker: false));
        Assert.True(property.CanBeViewedBy(Guid.NewGuid(), isBroker: false));
    }
}
