namespace Brokerage.Api.Models.Brokers;

/// <summary>How many of a broker's contracts ended in a sale.</summary>
public sealed class BrokerStatsResponse
{
    /// <summary>The broker.</summary>
    public required Guid BrokerId { get; init; }

    /// <summary>Signed representation contracts.</summary>
    public required int Contracts { get; init; }

    /// <summary>Contracts whose property the broker sold.</summary>
    public required int Sold { get; init; }

    /// <summary>Sold contracts as a percentage of all contracts, with one decimal; 0 without contracts.</summary>
    public required decimal ConversionPercent { get; init; }
}
