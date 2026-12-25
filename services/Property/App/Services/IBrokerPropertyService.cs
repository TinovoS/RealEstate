using Property.App.DTOs;

namespace Property.App.Services;

/// <summary>The properties a broker represents (PR-6).</summary>
public interface IBrokerPropertyService
{
    /// <summary>The broker's represented properties, newest contract first, in every status from Represented on.</summary>
    Task<IReadOnlyList<BrokerPropertyResponse>> ListRepresentedAsync(Guid brokerId, CancellationToken cancellationToken);

    /// <exception cref="Core.Exceptions.PropertyNotFoundException">No such property, or another broker's (404).</exception>
    Task<BrokerPropertyResponse> GetRepresentedAsync(Guid brokerId, Guid propertyId, CancellationToken cancellationToken);

    /// <summary>Replaces the listing's details; the seller's expected price stays. Only while Represented.</summary>
    /// <exception cref="Core.Exceptions.PropertyNotFoundException">No such property, or another broker's (404).</exception>
    /// <exception cref="Core.Exceptions.PropertyStatusConflictException">Not Represented (409).</exception>
    /// <exception cref="Core.Exceptions.BusinessRuleViolationException">Broken rules, by field (400).</exception>
    Task<BrokerPropertyResponse> UpdateListingAsync(Guid brokerId, Guid propertyId, PropertyDetailsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Handles <c>BrokerContractSigned</c>: the property becomes Represented by the broker at the agreed price.
    /// A repeated event changes nothing.
    /// </summary>
    Task AssignBrokerAsync(RealEstate.Contracts.Events.BrokerContractSigned signed, CancellationToken cancellationToken);
}
