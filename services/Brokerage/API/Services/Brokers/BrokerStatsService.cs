using Brokerage.Api.Models.Brokers;
using Brokerage.Core.Interfaces;

namespace Brokerage.Api.Services.Brokers;

/// <summary>Numbers about a broker's work.</summary>
public sealed class BrokerStatsService(IContractRepository contractRepository)
{
    /// <summary>Counts the broker's contracts and sales. A broker without contracts gets zeros.</summary>
    public async Task<BrokerStatsResponse> GetBrokerStatsAsync(Guid brokerId, CancellationToken cancellationToken = default)
    {
        var contracts = await contractRepository.ListByBrokerAsync(brokerId, cancellationToken);
        var sold = contracts.Count(contract => contract.IsSold);

        return new BrokerStatsResponse
        {
            BrokerId = brokerId,
            Contracts = contracts.Count,
            Sold = sold,
            ConversionPercent = contracts.Count == 0 ? 0 : Math.Round(sold * 100m / contracts.Count, 1),
        };
    }
}
