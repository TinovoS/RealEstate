using System.ComponentModel.DataAnnotations;

namespace Sales.Api;

/// <summary>Auction settings from the <c>Auction</c> section.</summary>
public sealed class AuctionOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Auction";

    /// <summary>Time from the start to the end of an auction.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "90.00:00:00")]
    public TimeSpan Duration { get; set; } = TimeSpan.FromDays(7);
}
