using Microsoft.Extensions.Logging.Abstractions;
using Property.App.DTOs;
using Property.App.Services;
using Property.Core.Enums;
using Property.Core.Exceptions;
using RealEstate.Contracts.Events;

namespace Property.Tests;

/// <summary>The seller's actions in the App layer, with a fake repository and publisher.</summary>
public sealed class SellerPropertyServiceTests
{
    private static readonly Guid OtherSellerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly FakePropertyRepository repository = new();
    private readonly FakeEventPublisher events = new();
    private readonly FakeImageStorage storage = new();
    private readonly FixedTimeProvider clock = new(PropertyTestData.Now);
    private readonly SellerPropertyService service;

    public SellerPropertyServiceTests() =>
        service = new SellerPropertyService(repository, events, storage, clock, NullLogger<SellerPropertyService>.Instance);

    internal static PropertyDetailsRequest ApartmentRequest() => new()
    {
        Title = "Dvoiposoban stan na Vračaru",
        Description = "Svetao stan blizu Hrama, renoviran 2023, odmah useljiv.",
        Type = PropertyType.Apartment,
        City = "Beograd",
        Municipality = "Vračar",
        Address = "Njegoševa 12",
        AreaM2 = 64.5m,
        Rooms = 2.5m,
        Floor = 3,
        TotalFloors = 5,
        YearBuilt = 1965,
        Heating = HeatingType.District,
        Condition = PropertyCondition.Renovated,
        HasElevator = true,
        IsRegistered = true,
        ExpectedPrice = 210_000m,
    };

    [Fact]
    public async Task Create_SavesADraftOfThisSeller()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);

        var saved = Assert.Single(repository.Stored);
        Assert.Equal(created.Id, saved.Id);
        Assert.Equal(PropertyTestData.SellerId, saved.SellerId);
        Assert.Equal(PropertyStatus.Draft, created.Status);
        Assert.Equal("Njegoševa 12", created.Address);
        Assert.Equal(210_000m, created.ExpectedPrice);
        Assert.Equal(PropertyTestData.Now, created.CreatedAt);
        Assert.Empty(events.Published);
    }

    [Fact]
    public async Task Create_WithoutTypeAreaAndPrice_ReportsEachField()
    {
        var request = new PropertyDetailsRequest { Title = "Stan" };

        var error = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            service.CreateAsync(PropertyTestData.SellerId, request, default));

        Assert.Equal(["AreaM2", "ExpectedPrice", "Type"], error.Errors.Keys.Order());
        Assert.Empty(repository.Stored);
    }

    [Fact]
    public async Task Create_BrokenRules_SavesNothing()
    {
        var request = ApartmentRequest() with { Rooms = 2.3m };

        var error = await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            service.CreateAsync(PropertyTestData.SellerId, request, default));

        Assert.Contains("Rooms", error.Errors.Keys);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task ListMine_ShowsOnlyMyProperties_NewestFirst()
    {
        var older = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        clock.Now = clock.Now.AddMinutes(5);
        var newer = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        await service.CreateAsync(OtherSellerId, ApartmentRequest(), default);

        var mine = await service.ListMineAsync(PropertyTestData.SellerId, default);

        Assert.Equal([newer.Id, older.Id], mine.Select(property => property.Id));
    }

    [Fact]
    public async Task GetMine_OtherSellersProperty_IsNotFound()
    {
        var theirs = await service.CreateAsync(OtherSellerId, ApartmentRequest(), default);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.GetMineAsync(PropertyTestData.SellerId, theirs.Id, default));
    }

    [Fact]
    public async Task GetMine_UnknownId_IsNotFound() =>
        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.GetMineAsync(PropertyTestData.SellerId, Guid.NewGuid(), default));

    [Fact]
    public async Task Update_Draft_ChangesDetails()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        clock.Now = clock.Now.AddHours(1);
        var changed = new PropertyDetailsRequest
        {
            Title = "Plac na Fruškoj gori",
            Description = "Građevinski plac sa pogledom, struja i voda na parceli.",
            Type = PropertyType.Land,
            City = "Sremski Karlovci",
            Municipality = "Sremski Karlovci",
            Address = "Stražilovska bb",
            AreaM2 = 1200m,
            ExpectedPrice = 45_000m,
        };

        var updated = await service.UpdateAsync(PropertyTestData.SellerId, created.Id, changed, default);

        Assert.Equal(PropertyType.Land, updated.Type);
        Assert.Equal(clock.Now, updated.UpdatedAt);
        Assert.Equal(PropertyType.Land, Assert.Single(repository.Stored).Type);
    }

    [Fact]
    public async Task Update_OtherSellersProperty_IsNotFoundAndUnchanged()
    {
        var theirs = await service.CreateAsync(OtherSellerId, ApartmentRequest(), default);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.UpdateAsync(PropertyTestData.SellerId, theirs.Id, ApartmentRequest(), default));
    }

    [Fact]
    public async Task Update_AfterOpening_IsAConflict()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        await service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() =>
            service.UpdateAsync(PropertyTestData.SellerId, created.Id, ApartmentRequest(), default));
    }

    [Fact]
    public async Task Delete_Draft_RemovesIt()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);

        await service.DeleteAsync(PropertyTestData.SellerId, created.Id, default);

        Assert.Empty(repository.Stored);
    }

    [Fact]
    public async Task Delete_AfterOpening_IsAConflictAndKeepsIt()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        await service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() =>
            service.DeleteAsync(PropertyTestData.SellerId, created.Id, default));

        Assert.Single(repository.Stored);
    }

    [Fact]
    public async Task Delete_OtherSellersProperty_IsNotFoundAndKeepsIt()
    {
        var theirs = await service.CreateAsync(OtherSellerId, ApartmentRequest(), default);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.DeleteAsync(PropertyTestData.SellerId, theirs.Id, default));

        Assert.Single(repository.Stored);
    }

    [Fact]
    public async Task OpenForBrokers_SavesThenPublishesTheEvent()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        clock.Now = clock.Now.AddHours(2);

        var opened = await service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default);

        Assert.Equal(PropertyStatus.OpenForBrokers, opened.Status);
        Assert.Equal(clock.Now, opened.OpenedForBrokersAt);
        Assert.Equal(PropertyStatus.OpenForBrokers, Assert.Single(repository.Stored).Status);

        var published = Assert.IsType<PropertyOpenedForBrokers>(Assert.Single(events.Published));
        Assert.Equal(created.Id, published.PropertyId);
        Assert.Equal(PropertyTestData.SellerId, published.SellerId);
        Assert.Equal("Dvoiposoban stan na Vračaru", published.Title);
        Assert.Equal("Beograd", published.City);
    }

    [Fact]
    public async Task OpenForBrokers_Twice_IsAConflictAndPublishesOnce()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        await service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default);

        await Assert.ThrowsAsync<PropertyStatusConflictException>(() =>
            service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default));

        Assert.Single(events.Published);
    }

    [Fact]
    public async Task OpenForBrokers_RabbitMqDown_StillOpensTheProperty()
    {
        var created = await service.CreateAsync(PropertyTestData.SellerId, ApartmentRequest(), default);
        events.Fail = true;

        var opened = await service.OpenForBrokersAsync(PropertyTestData.SellerId, created.Id, default);

        Assert.Equal(PropertyStatus.OpenForBrokers, opened.Status);
        Assert.Equal(PropertyStatus.OpenForBrokers, Assert.Single(repository.Stored).Status);
    }

    [Fact]
    public async Task OpenForBrokers_OtherSellersProperty_IsNotFoundAndPublishesNothing()
    {
        var theirs = await service.CreateAsync(OtherSellerId, ApartmentRequest(), default);

        await Assert.ThrowsAsync<PropertyNotFoundException>(() =>
            service.OpenForBrokersAsync(PropertyTestData.SellerId, theirs.Id, default));

        Assert.Empty(events.Published);
    }
}
