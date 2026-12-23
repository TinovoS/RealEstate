using Property.Core.Entities;
using Property.Core.Interfaces;
using RealEstate.Contracts;

namespace Property.Tests;

/// <summary>Properties in a list instead of PostgreSQL.</summary>
internal sealed class FakePropertyRepository : IPropertyRepository
{
    private readonly List<RealEstateProperty> stored = [];
    private readonly List<RealEstateProperty> pendingAdds = [];
    private readonly List<RealEstateProperty> pendingRemoves = [];

    /// <summary>What is saved, after <see cref="SaveChangesAsync"/>.</summary>
    public IReadOnlyList<RealEstateProperty> Stored => stored;

    /// <summary>How many times changes were saved.</summary>
    public int SaveCount { get; private set; }

    /// <summary>Puts a property straight into the store (test setup).</summary>
    public void Seed(RealEstateProperty property) => stored.Add(property);

    public Task<RealEstateProperty?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(stored.FirstOrDefault(property => property.Id == id));

    public Task<IReadOnlyList<RealEstateProperty>> ListBySellerAsync(Guid sellerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RealEstateProperty>>(
            stored.Where(property => property.SellerId == sellerId).OrderByDescending(property => property.CreatedAt).ToList());

    public void Add(RealEstateProperty property) => pendingAdds.Add(property);

    public void Remove(RealEstateProperty property) => pendingRemoves.Add(property);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        stored.AddRange(pendingAdds);
        stored.RemoveAll(pendingRemoves.Contains);
        pendingAdds.Clear();
        pendingRemoves.Clear();
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>Keeps published events in a list; can be told to fail like a RabbitMQ that is down.</summary>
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
            throw new InvalidOperationException("RabbitMQ is down.");
        }

        published.Add(@event);
        return Task.CompletedTask;
    }
}

/// <summary>A clock that stands still unless the test moves it.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
