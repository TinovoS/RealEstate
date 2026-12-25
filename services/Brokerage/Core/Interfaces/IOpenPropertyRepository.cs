using Brokerage.Core.Entities;

namespace Brokerage.Core.Interfaces;

/// <summary>Properties open for broker offers (<c>brokerage_open_properties</c>).</summary>
public interface IOpenPropertyRepository
{
    Task<OpenProperty?> GetByIdAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>The properties with these ids (missing ids are skipped).</summary>
    Task<IReadOnlyList<OpenProperty>> ListByIdsAsync(IReadOnlyCollection<Guid> propertyIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the property unless one with the same id is already there. RabbitMQ can deliver an event more than once,
    /// so a second delivery must not fail. Returns <c>false</c> when it was already saved.
    /// </summary>
    Task<bool> AddIfNewAsync(OpenProperty property, CancellationToken cancellationToken = default);
}
