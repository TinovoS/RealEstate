using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.Tests;

/// <summary>Valid details to start from; each test changes only what it checks.</summary>
internal static class PropertyTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    public static readonly Guid SellerId = Guid.Parse("10e532cb-444a-47f4-8df3-5a4794644ff6");

    public static readonly Guid BrokerId = Guid.Parse("7b1f6f0e-3c55-4f7a-9d0e-2a1c7f6b9e11");

    public static PropertyDetails Apartment() => new()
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
        HasTerrace = true,
        IsRegistered = true,
        ExpectedPrice = 210_000m,
    };

    public static PropertyDetails Land() => new()
    {
        Title = "Plac na Fruškoj gori",
        Description = "Građevinski plac sa pogledom, struja i voda na parceli.",
        Type = PropertyType.Land,
        City = "Sremski Karlovci",
        Municipality = "Sremski Karlovci",
        Address = "Stražilovska bb",
        AreaM2 = 1200m,
        IsRegistered = true,
        ExpectedPrice = 45_000m,
    };

    public static RealEstateProperty Draft() => RealEstateProperty.Create(SellerId, Apartment(), Now);
}

/// <summary>Properties in any status, for the list and visibility tests.</summary>
internal static class PropertyFactory
{
    private static readonly DateTimeOffset Now = PropertyTestData.Now;

    /// <summary>A property brought to this status the only way the domain allows: step by step.</summary>
    public static RealEstateProperty InStatus(
        PropertyStatus status,
        PropertyDetails? details = null,
        decimal agreedPrice = 200_000m,
        Guid? sellerId = null,
        DateTimeOffset? createdAt = null)
    {
        var property = RealEstateProperty.Create(sellerId ?? PropertyTestData.SellerId, details ?? PropertyTestData.Apartment(), createdAt ?? Now);

        if (status == PropertyStatus.Draft)
        {
            return property;
        }

        property.OpenForBrokers(Now);
        if (status == PropertyStatus.OpenForBrokers)
        {
            return property;
        }

        property.AssignBroker(PropertyTestData.BrokerId, agreedPrice, Now);
        if (status == PropertyStatus.Represented)
        {
            return property;
        }

        property.MarkListed(Now);
        if (status == PropertyStatus.Listed)
        {
            return property;
        }

        property.MarkSold(Now);
        return property;
    }
}
