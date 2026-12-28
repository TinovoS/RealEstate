using Brokerage.App.DTOs;
using RealEstate.Contracts.Events;

namespace Brokerage.App.Services;

/// <summary>The representation contract.</summary>
public interface IContractService
{
    /// <summary>
    /// The broker confirms the offer the seller accepted: the contract is saved, then <c>BrokerContractSigned</c> is published.
    /// </summary>
    /// <exception cref="Core.Exceptions.BusinessRuleViolationException">No offer id (400).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferNotFoundException">No such offer, or another broker's (404).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">The offer was not accepted, or the contract is already signed (409).</exception>
    Task<ContractResponse> SignAsync(Guid brokerId, string brokerEmail, SignContractRequest request, CancellationToken cancellationToken = default);

    /// <summary>The contracts where the user is the seller or the broker, newest first.</summary>
    Task<IReadOnlyList<ContractResponse>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <exception cref="Core.Exceptions.ContractNotFoundException">No such contract, or the user is not a party to it (404).</exception>
    Task<ContractResponse> GetMineAsync(Guid userId, Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Records the sale on the contract of the property. A repeated event changes nothing.</summary>
    /// <exception cref="Core.Exceptions.ContractNotFoundException">No contract for the property with this seller and broker.</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">Another sale is already recorded.</exception>
    Task RecordSaleAsync(SaleCompleted sale, CancellationToken cancellationToken = default);

    /// <summary>Records a failed sale on the contract of the property. A repeated event changes nothing.</summary>
    /// <exception cref="Core.Exceptions.ContractNotFoundException">No contract for the property with this broker.</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">The property is already sold.</exception>
    Task RecordFailedSaleAsync(SaleFailed sale, CancellationToken cancellationToken = default);
}
