namespace Property.Core.Search;

/// <summary>Order of a property list. Sent as text, e.g. <c>sort=PriceLowToHigh</c>.</summary>
public enum PropertySort
{
    /// <summary>Newest first (default).</summary>
    Newest,

    /// <summary>Cheapest first; properties without a price last.</summary>
    PriceLowToHigh,

    /// <summary>Most expensive first; properties without a price last.</summary>
    PriceHighToLow,

    /// <summary>Largest area first.</summary>
    LargestArea,
}
