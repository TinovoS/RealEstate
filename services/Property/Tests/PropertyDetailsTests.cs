using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.Tests;

/// <summary>The rules for the fields the seller fills in.</summary>
public sealed class PropertyDetailsTests
{
    private static IReadOnlyDictionary<string, string[]> Validate(PropertyDetails details) =>
        details.Validate(PropertyTestData.Now.Year);

    [Fact]
    public void ValidApartment_HasNoErrors() => Assert.Empty(Validate(PropertyTestData.Apartment()));

    [Fact]
    public void ValidLand_HasNoErrors() => Assert.Empty(Validate(PropertyTestData.Land()));

    [Fact]
    public void ValidHouse_WithoutFloor_HasNoErrors()
    {
        var house = PropertyTestData.Apartment() with { Type = PropertyType.House, Floor = null, TotalFloors = 2 };

        Assert.Empty(Validate(house));
    }

    [Fact]
    public void Commercial_WithoutRoomsAndFloor_HasNoErrors()
    {
        var office = PropertyTestData.Apartment() with { Type = PropertyType.Commercial, Rooms = null, Floor = null, TotalFloors = null };

        Assert.Empty(Validate(office));
    }

    [Theory]
    [InlineData("", "Title")]
    [InlineData("Stan", "Title")]
    [InlineData("   ", "Title")]
    public void ShortOrEmptyTitle_IsAnError(string title, string field)
    {
        var errors = Validate(PropertyTestData.Apartment() with { Title = title });

        Assert.Contains(field, errors.Keys);
    }

    [Fact]
    public void TooLongDescription_IsAnError()
    {
        var details = PropertyTestData.Apartment() with { Description = new string('a', PropertyDetails.MaxDescriptionLength + 1) };

        Assert.Contains("Description", Validate(details).Keys);
    }

    [Fact]
    public void MissingTextFields_AreErrors_EvenWhenNull()
    {
        var details = PropertyTestData.Apartment() with { City = null!, Municipality = "", Address = " " };

        var errors = Validate(details);

        Assert.Contains("City", errors.Keys);
        Assert.Contains("Municipality", errors.Keys);
        Assert.Contains("Address", errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(1_000_001)]
    public void AreaOutOfRange_IsAnError(decimal area) =>
        Assert.Contains("AreaM2", Validate(PropertyTestData.Apartment() with { AreaM2 = area }).Keys);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1_000_000_001)]
    public void PriceOutOfRange_IsAnError(decimal price) =>
        Assert.Contains("ExpectedPrice", Validate(PropertyTestData.Apartment() with { ExpectedPrice = price }).Keys);

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(2.5)]
    [InlineData(50)]
    public void RoomsInHalfSteps_AreValid(decimal rooms) =>
        Assert.Empty(Validate(PropertyTestData.Apartment() with { Rooms = rooms }));

    [Theory]
    [InlineData(0)]
    [InlineData(2.3)]
    [InlineData(51)]
    public void RoomsNotInHalfSteps_AreAnError(decimal rooms) =>
        Assert.Contains("Rooms", Validate(PropertyTestData.Apartment() with { Rooms = rooms }).Keys);

    [Fact]
    public void FloorAboveTotalFloors_IsAnError() =>
        Assert.Contains("Floor", Validate(PropertyTestData.Apartment() with { Floor = 6, TotalFloors = 5 }).Keys);

    [Theory]
    [InlineData(-2, true)]
    [InlineData(0, true)]
    [InlineData(-3, false)]
    public void Floor_FromSecondBasement(int floor, bool valid)
    {
        var errors = Validate(PropertyTestData.Apartment() with { Floor = floor });

        Assert.Equal(valid, !errors.ContainsKey("Floor"));
    }

    [Theory]
    [InlineData(1799, false)]
    [InlineData(1800, true)]
    [InlineData(2031, true)]
    [InlineData(2032, false)]
    public void YearBuilt_From1800ToFiveYearsAhead(int year, bool valid)
    {
        var errors = Validate(PropertyTestData.Apartment() with { YearBuilt = year });

        Assert.Equal(valid, !errors.ContainsKey("YearBuilt"));
    }

    [Fact]
    public void Apartment_WithoutRoomsFloorsHeatingAndCondition_HasAnErrorForEach()
    {
        var details = PropertyTestData.Apartment() with { Rooms = null, Floor = null, TotalFloors = null, Heating = null, Condition = null };

        var errors = Validate(details);

        Assert.Equal(["Condition", "Floor", "Heating", "Rooms", "TotalFloors"], errors.Keys.Order());
    }

    [Fact]
    public void Land_WithBuildingFields_HasAnErrorForEach()
    {
        var details = PropertyTestData.Land() with
        {
            Rooms = 2,
            Floor = 1,
            TotalFloors = 2,
            YearBuilt = 2000,
            Heating = HeatingType.Electric,
            Condition = PropertyCondition.Good,
        };

        var errors = Validate(details);

        Assert.Equal(["Condition", "Floor", "Heating", "Rooms", "TotalFloors", "YearBuilt"], errors.Keys.Order());
    }

    [Fact]
    public void House_WithFloor_IsAnError() =>
        Assert.Contains("Floor", Validate(PropertyTestData.Apartment() with { Type = PropertyType.House }).Keys);

    [Fact]
    public void UnknownEnumValues_AreErrors()
    {
        var details = PropertyTestData.Apartment() with
        {
            Type = (PropertyType)99,
            Heating = (HeatingType)99,
            Condition = (PropertyCondition)99,
        };

        var errors = Validate(details);

        Assert.Contains("Type", errors.Keys);
        Assert.Contains("Heating", errors.Keys);
        Assert.Contains("Condition", errors.Keys);
    }
}
