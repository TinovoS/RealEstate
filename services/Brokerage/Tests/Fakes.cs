using System.Collections.Concurrent;
using Brokerage.Core.Entities;
using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using RealEstate.Contracts;

namespace Brokerage.Tests;

/// <summary>In-memory repository, same behaviour as the database version: a repeated id is not saved again.</summary>
internal sealed class FakeOpenPropertyRepository : IOpenPropertyRepository
{
    private readonly ConcurrentDictionary<Guid, OpenProperty> properties = new();

    public IReadOnlyCollection<OpenProperty> All => properties.Values.ToList();

    public Task<OpenProperty?> GetByIdAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(properties.GetValueOrDefault(propertyId));

    public Task<IReadOnlyList<OpenProperty>> ListByIdsAsync(IReadOnlyCollection<Guid> propertyIds, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpenProperty>>(properties.Values.Where(p => propertyIds.Contains(p.PropertyId)).ToList());

    public Task<bool> AddIfNewAsync(OpenProperty property, CancellationToken cancellationToken = default) =>
        Task.FromResult(properties.TryAdd(property.PropertyId, property));

    /// <summary>A property open for brokers, as if the event had arrived.</summary>
    public OpenProperty AddOpen(Guid? sellerId = null, string title = "Stan na Vračaru")
    {
        var property = OpenProperty.Create(Guid.NewGuid(), sellerId ?? Guid.NewGuid(), title, "Beograd", BrokerageTestData.Now);
        properties[property.PropertyId] = property;
        return property;
    }
}

/// <summary>
/// In-memory offers. Like the database, saving fails when two pending offers of one broker for one property exist.
/// </summary>
internal sealed class FakeBrokerOfferRepository : IBrokerOfferRepository
{
    private readonly List<BrokerOffer> saved = [];
    private readonly List<BrokerOffer> added = [];

    public IReadOnlyList<BrokerOffer> All => saved;

    public int SaveCount { get; private set; }

    public Task<BrokerOffer?> GetByIdAsync(Guid offerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(saved.FirstOrDefault(o => o.Id == offerId));

    public Task<IReadOnlyList<BrokerOffer>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BrokerOffer>>(saved.Where(o => o.BrokerId == brokerId).OrderByDescending(o => o.CreatedAt).ToList());

    public Task<IReadOnlyList<BrokerOffer>> ListByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BrokerOffer>>(saved.Where(o => o.PropertyId == propertyId).ToList());

    public Task<BrokerOffer?> FindPendingAsync(Guid propertyId, Guid brokerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(saved.FirstOrDefault(o => o.PropertyId == propertyId && o.BrokerId == brokerId && o.Status == BrokerOfferStatus.Pending));

    public void Add(BrokerOffer offer) => added.Add(offer);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var all = saved.Concat(added).ToList();
        if (all.Where(o => o.Status == BrokerOfferStatus.Pending).GroupBy(o => (o.PropertyId, o.BrokerId)).Any(g => g.Count() > 1))
        {
            added.Clear();
            throw new BrokerOfferConflictException("You already have an active offer for this property.");
        }

        saved.AddRange(added);
        added.Clear();
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>In-memory contracts; like the database, one contract per property.</summary>
internal sealed class FakeContractRepository : IContractRepository
{
    private readonly List<RepresentationContract> saved = [];
    private readonly List<RepresentationContract> added = [];

    public IReadOnlyList<RepresentationContract> All => saved;

    public Task<RepresentationContract?> GetByIdAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        Task.FromResult(saved.FirstOrDefault(c => c.Id == contractId));

    public Task<RepresentationContract?> GetByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(saved.FirstOrDefault(c => c.PropertyId == propertyId));

    public Task<IReadOnlyList<RepresentationContract>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RepresentationContract>>(saved.Where(c => c.IsPartyTo(userId)).OrderByDescending(c => c.SignedAt).ToList());

    public Task<IReadOnlyList<RepresentationContract>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RepresentationContract>>(saved.Where(c => c.BrokerId == brokerId).ToList());

    public void Add(RepresentationContract contract) => added.Add(contract);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (saved.Concat(added).GroupBy(c => c.PropertyId).Any(g => g.Count() > 1))
        {
            added.Clear();
            throw new BrokerOfferConflictException("The contract for this property is already signed.");
        }

        saved.AddRange(added);
        added.Clear();
        return Task.CompletedTask;
    }
}

/// <summary>Remembers published events instead of sending them to the queue; can pretend the queue is down.</summary>
internal sealed class FakeEventPublisher : IEventPublisher
{
    private readonly List<object> published = [];

    public IReadOnlyList<object> Published => published;

    public bool Fail { get; set; }

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : class
    {
        if (Fail)
        {
            throw new InvalidOperationException("The queue is down.");
        }

        published.Add(@event);
        return Task.CompletedTask;
    }
}

/// <summary>A clock that always shows the same time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal static class BrokerageTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);
}
