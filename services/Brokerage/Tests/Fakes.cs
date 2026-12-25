using System.Collections.Concurrent;
using Brokerage.Core.Entities;
using Brokerage.Core.Interfaces;

namespace Brokerage.Tests;

/// <summary>In-memory repository, same behaviour as the database version: a repeated id is not saved again.</summary>
internal sealed class FakeOpenPropertyRepository : IOpenPropertyRepository
{
    private readonly ConcurrentDictionary<Guid, OpenProperty> properties = new();

    public IReadOnlyCollection<OpenProperty> All => properties.Values.ToList();

    public Task<OpenProperty?> GetByIdAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(properties.GetValueOrDefault(propertyId));

    public Task<bool> AddIfNewAsync(OpenProperty property, CancellationToken cancellationToken = default) =>
        Task.FromResult(properties.TryAdd(property.PropertyId, property));
}

/// <summary>A clock that always shows the same time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal static class BrokerageTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);
}
