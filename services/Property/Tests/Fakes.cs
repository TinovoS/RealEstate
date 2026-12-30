using Property.Core.Entities;
using Property.Core.Interfaces;
using Property.Core.Search;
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

    /// <summary>Makes the next <see cref="SaveChangesAsync"/> fail, like a database that went down.</summary>
    public bool FailOnSave { get; set; }

    /// <summary>Puts a property straight into the store (test setup).</summary>
    public void Seed(RealEstateProperty property) => stored.Add(property);

    public Task<RealEstateProperty?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(stored.FirstOrDefault(property => property.Id == id));

    public Task<IReadOnlyList<RealEstateProperty>> ListBySellerAsync(Guid sellerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RealEstateProperty>>(
            stored.Where(property => property.SellerId == sellerId).OrderByDescending(property => property.CreatedAt).ToList());

    public Task<IReadOnlyList<RealEstateProperty>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RealEstateProperty>>(
            stored.Where(property => property.RepresentingBrokerId == brokerId).OrderByDescending(property => property.RepresentedAt).ToList());

    // The same filter and order as the database: both come from PropertySearchCriteria.
    public Task<PagedResult<RealEstateProperty>> SearchAsync(PropertySearchCriteria criteria, CancellationToken cancellationToken)
    {
        var matching = stored.AsQueryable().Where(criteria.ToFilter());
        var page = criteria.ApplyOrder(matching).Skip(criteria.Skip).Take(PropertySearchCriteria.PageSize).ToList();

        return Task.FromResult(new PagedResult<RealEstateProperty>(page, matching.Count()));
    }

    public void Add(RealEstateProperty property) => pendingAdds.Add(property);

    public void Remove(RealEstateProperty property) => pendingRemoves.Add(property);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (FailOnSave)
        {
            pendingAdds.Clear();
            pendingRemoves.Clear();
            throw new InvalidOperationException("The database is down.");
        }

        stored.AddRange(pendingAdds);
        stored.RemoveAll(pendingRemoves.Contains);
        pendingAdds.Clear();
        pendingRemoves.Clear();
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>Keeps published events in a list; can be told to fail like a queue that is down.</summary>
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

/// <summary>A clock that stands still unless the test moves it.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Image files in memory instead of on disk.</summary>
internal sealed class FakeImageStorage : IImageStorage
{
    private readonly Dictionary<string, byte[]> files = [];

    public IReadOnlyDictionary<string, byte[]> Files => files;

    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        files[key] = copy.ToArray();
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        files.Remove(key);
        return Task.CompletedTask;
    }

    /// <summary>Puts a file straight into the store (test setup).</summary>
    public void Put(string key, byte[] bytes) => files[key] = bytes;
}

/// <summary>The smallest byte arrays that look like each image type.</summary>
internal static class TestImages
{
    public static byte[] Jpeg(int size = 1024) => Fill([0xFF, 0xD8, 0xFF, 0xE0], size);

    public static byte[] Png(int size = 1024) => Fill([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], size);

    /// <summary>A PDF document (starts with "%PDF-").</summary>
    public static byte[] Pdf(int size = 1024) => Fill("%PDF-1.7"u8.ToArray(), size);

    /// <summary>A Windows program (starts with "MZ"), renamed to .jpg in the tests.</summary>
    public static byte[] Exe(int size = 1024) => Fill([0x4D, 0x5A, 0x90, 0x00], size);

    private static byte[] Fill(byte[] header, int size)
    {
        var bytes = new byte[size];
        header.CopyTo(bytes, 0);
        return bytes;
    }
}
