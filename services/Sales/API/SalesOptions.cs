using System.ComponentModel.DataAnnotations;

namespace Sales.Api;

/// <summary>Waiting times from the <c>Sales</c> section.</summary>
public sealed class SalesOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Sales";

    /// <summary>Time from the start to the end of an auction.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "90.00:00:00")]
    public TimeSpan AuctionDuration { get; set; } = TimeSpan.FromDays(7);

    /// <summary>Time from the contact exchange to the first question about the sale.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan FirstFollowUpAfter { get; set; } = TimeSpan.FromDays(7);

    /// <summary>Time from the contact exchange to the second question about the sale.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan SecondFollowUpAfter { get; set; } = TimeSpan.FromDays(30);
}
