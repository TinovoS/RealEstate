using System.ComponentModel.DataAnnotations;

namespace Sales.Api.Models.Auctions;

/// <summary>Body to open an auction. All prices are in whole euros.</summary>
public sealed class AuctionOpenRequest
{
    /// <summary>Property for sale.</summary>
    public required Guid PropertyId { get; set; }

    /// <summary>Lowest first bid.</summary>
    [Range(1, 1_000_000_000)]
    public required int StartingPrice { get; set; }

    /// <summary>Lowest difference between two bids.</summary>
    [Range(1, 1_000_000_000)]
    public required int MinimumStep { get; set; }
}
