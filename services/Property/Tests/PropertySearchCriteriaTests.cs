using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Search;

namespace Property.Tests;

/// <summary>The search filter, order, paging and checks, run in memory (the same expression EF turns into SQL).</summary>
public sealed class PropertySearchCriteriaTests
{
    private static readonly IReadOnlyCollection<PropertyStatus> Public = RealEstateProperty.PublicStatuses;

    private static List<RealEstateProperty> Run(IEnumerable<RealEstateProperty> properties, PropertySearchCriteria criteria) =>
        criteria.ApplyOrder(properties.AsQueryable().Where(criteria.ToFilter())).Skip(criteria.Skip).Take(PropertySearchCriteria.PageSize).ToList();

    private static PropertyDetails In(string city, string municipality = "Centar") =>
        PropertyTestData.Apartment() with { City = city, Municipality = municipality };

    [Fact]
    public void OnlyTheGivenStatusesMatch()
    {
        var all = Enum.GetValues<PropertyStatus>().Select(status => PropertyFactory.InStatus(status)).ToList();

        var found = Run(all, new PropertySearchCriteria { Statuses = Public });

        Assert.Equal(
            [PropertyStatus.Represented, PropertyStatus.Listed, PropertyStatus.Sold],
            found.Select(property => property.Status).Order());
    }

    [Fact]
    public void City_IsExactAndCaseIsIgnored()
    {
        var beograd = PropertyFactory.InStatus(PropertyStatus.Listed, In("Beograd"));
        var noviSad = PropertyFactory.InStatus(PropertyStatus.Listed, In("Novi Sad"));

        Assert.Equal([beograd.Id], Run([beograd, noviSad], new PropertySearchCriteria { Statuses = Public, City = " beograd " }).Select(p => p.Id));
        Assert.Empty(Run([beograd, noviSad], new PropertySearchCriteria { Statuses = Public, City = "Beo" }));
    }

    [Fact]
    public void Municipality_WithSerbianLetters_IsFound()
    {
        var vracar = PropertyFactory.InStatus(PropertyStatus.Listed, In("Beograd", "Vračar"));
        var zemun = PropertyFactory.InStatus(PropertyStatus.Listed, In("Beograd", "Zemun"));

        var found = Run([vracar, zemun], new PropertySearchCriteria { Statuses = Public, Municipality = "VRAČAR" });

        Assert.Equal([vracar.Id], found.Select(p => p.Id));
    }

    [Fact]
    public void TypeAreaAndRooms_Filter()
    {
        var small = PropertyFactory.InStatus(PropertyStatus.Listed, PropertyTestData.Apartment() with { AreaM2 = 40, Rooms = 1.5m });
        var large = PropertyFactory.InStatus(PropertyStatus.Listed, PropertyTestData.Apartment() with { AreaM2 = 90, Rooms = 3.5m });
        var land = PropertyFactory.InStatus(PropertyStatus.Listed, PropertyTestData.Land());

        Assert.Equal([land.Id], Run([small, large, land], new PropertySearchCriteria { Statuses = Public, Type = PropertyType.Land }).Select(p => p.Id));
        Assert.Equal([large.Id], Run([small, large], new PropertySearchCriteria { Statuses = Public, MinAreaM2 = 50, MaxAreaM2 = 100 }).Select(p => p.Id));
        Assert.Equal([small.Id], Run([small, large, land], new PropertySearchCriteria { Statuses = Public, MaxRooms = 2 }).Select(p => p.Id));
    }

    [Fact]
    public void Price_UsesThePublicPrice_AndSkipsPropertiesWithout()
    {
        var cheap = PropertyFactory.InStatus(PropertyStatus.Listed, agreedPrice: 90_000m);
        var dear = PropertyFactory.InStatus(PropertyStatus.Listed, agreedPrice: 300_000m);
        var open = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        var everything = new PropertySearchCriteria { Statuses = [.. Public, PropertyStatus.OpenForBrokers], MaxPrice = 100_000m };

        Assert.Equal([cheap.Id], Run([cheap, dear, open], everything).Select(p => p.Id));
    }

    [Fact]
    public void PriceSort_PutsPropertiesWithoutAPriceLast()
    {
        var cheap = PropertyFactory.InStatus(PropertyStatus.Listed, agreedPrice: 90_000m);
        var dear = PropertyFactory.InStatus(PropertyStatus.Listed, agreedPrice: 300_000m);
        var open = PropertyFactory.InStatus(PropertyStatus.OpenForBrokers);
        var statuses = new[] { PropertyStatus.Listed, PropertyStatus.OpenForBrokers };

        var lowToHigh = Run([open, dear, cheap], new PropertySearchCriteria { Statuses = statuses, Sort = PropertySort.PriceLowToHigh });
        var highToLow = Run([open, cheap, dear], new PropertySearchCriteria { Statuses = statuses, Sort = PropertySort.PriceHighToLow });

        Assert.Equal([cheap.Id, dear.Id, open.Id], lowToHigh.Select(p => p.Id));
        Assert.Equal([dear.Id, cheap.Id, open.Id], highToLow.Select(p => p.Id));
    }

    [Fact]
    public void DefaultSort_IsNewestFirst()
    {
        var older = PropertyFactory.InStatus(PropertyStatus.Listed, createdAt: PropertyTestData.Now.AddDays(-2));
        var newer = PropertyFactory.InStatus(PropertyStatus.Listed, createdAt: PropertyTestData.Now.AddDays(-1));

        Assert.Equal([newer.Id, older.Id], Run([older, newer], new PropertySearchCriteria { Statuses = Public }).Select(p => p.Id));
    }

    [Fact]
    public void Pages_HaveTwentyItemsAndDoNotOverlap()
    {
        var all = Enumerable.Range(0, 45).Select(_ => PropertyFactory.InStatus(PropertyStatus.Listed)).ToList();

        var pages = Enumerable.Range(1, 3).Select(page => Run(all, new PropertySearchCriteria { Statuses = Public, Page = page })).ToList();

        Assert.Equal([20, 20, 5], pages.Select(page => page.Count));
        Assert.Equal(45, pages.SelectMany(page => page).Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void Validate_RejectsWrongPagesAndRanges()
    {
        var errors = new PropertySearchCriteria
        {
            Statuses = Public,
            Page = 0,
            MinPrice = 200,
            MaxPrice = 100,
            MinAreaM2 = -1,
            Type = (PropertyType)99,
        }.Validate();

        Assert.Equal(["MaxPrice", "MinAreaM2", "Page", "Type"], errors.Keys.Order());
    }

    [Fact]
    public void Validate_AcceptsNoFilters() => Assert.Empty(new PropertySearchCriteria { Statuses = Public }.Validate());
}
