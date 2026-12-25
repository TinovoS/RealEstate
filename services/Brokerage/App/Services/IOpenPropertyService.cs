using RealEstate.Contracts.Events;

namespace Brokerage.App.Services;

/// <summary>Keeps Brokerage's list of properties open for broker offers.</summary>
public interface IOpenPropertyService
{
    /// <summary>Remembers a property from <see cref="PropertyOpenedForBrokers"/>; a repeated event changes nothing.</summary>
    Task RecordAsync(PropertyOpenedForBrokers opened, CancellationToken cancellationToken = default);
}
