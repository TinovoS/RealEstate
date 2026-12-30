using Brokerage.App.Services;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Brokerage.Api.Consumers;

/// <summary>Records a failed sale on the broker's contract.</summary>
public sealed class SaleFailedConsumer(IContractService contracts) : IEventConsumer<SaleFailed>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(SaleFailed @event, CancellationToken cancellationToken)
    {
        await contracts.RecordFailedSaleAsync(@event, cancellationToken);
    }
}
