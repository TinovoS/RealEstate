using Brokerage.Core.Entities;

namespace Brokerage.Core.Interfaces;

/// <summary>Representation contracts (<c>brokerage_contracts</c>).</summary>
public interface IContractRepository
{
    Task<RepresentationContract?> GetByIdAsync(Guid contractId, CancellationToken cancellationToken = default);

    Task<RepresentationContract?> GetByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>The contracts where the user is the seller or the broker, newest first.</summary>
    Task<IReadOnlyList<RepresentationContract>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The contracts of one broker.</summary>
    Task<IReadOnlyList<RepresentationContract>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default);

    void Add(RepresentationContract contract);

    /// <exception cref="Exceptions.BrokerOfferConflictException">A contract for the same property was saved at the same moment.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
