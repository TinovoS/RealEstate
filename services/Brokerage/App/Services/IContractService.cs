using Brokerage.App.DTOs;

namespace Brokerage.App.Services;

/// <summary>The representation contract (BR-4).</summary>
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
}
