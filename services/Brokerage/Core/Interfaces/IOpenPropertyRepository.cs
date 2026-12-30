using Brokerage.Core.Entities;

namespace Brokerage.Core.Interfaces;

/// <summary>Properties open for broker offers (<c>brokerage_open_properties</c>).</summary>
public interface IOpenPropertyRepository
{
    Task<OpenProperty?> GetByIdAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>The properties with these ids (missing ids are skipped).</summary>
    Task<IReadOnlyList<OpenProperty>> ListByIdsAsync(IReadOnlyCollection<Guid> propertyIds, CancellationToken cancellationToken = default);

    /// <summary>Saves the property. Returns <c>false</c> when it is already saved.</summary>
    Task<bool> AddIfNewAsync(OpenProperty property, CancellationToken cancellationToken = default);
}
