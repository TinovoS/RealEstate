using Brokerage.App.Services;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Brokerage.Api.Consumers;

/// <summary>Records the sale on the broker's contract.</summary>
public sealed class SaleCompletedConsumer(IContractService contracts) : IEventConsumer<SaleCompleted>
{
    /// <inheritdoc />
    public async Task ConsumeAsync(SaleCompleted @event, CancellationToken cancellationToken)
    {
        await contracts.RecordSaleAsync(@event, cancellationToken);
    }
}
