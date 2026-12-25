using Microsoft.EntityFrameworkCore;
using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;
using Property.Core.Search;

namespace Property.Infrastructure.Data.Repositories;

/// <summary><see cref="IPropertyRepository"/> on <see cref="PropertyDbContext"/>.</summary>
internal sealed class PropertyRepository(PropertyDbContext database) : IPropertyRepository
{
    public Task<RealEstateProperty?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        database.Properties
            .Include(property => property.Images)
            .FirstOrDefaultAsync(property => property.Id == id, cancellationToken);

    public async Task<IReadOnlyList<RealEstateProperty>> ListBySellerAsync(Guid sellerId, CancellationToken cancellationToken) =>
        await database.Properties
            .AsNoTracking()
            .Include(property => property.Images)
            .Where(property => property.SellerId == sellerId)
            .OrderByDescending(property => property.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RealEstateProperty>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken) =>
        await database.Properties
            .AsNoTracking()
            .Include(property => property.Images)
            .Where(property => property.RepresentingBrokerId == brokerId)
            .OrderByDescending(property => property.RepresentedAt)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<RealEstateProperty>> SearchAsync(PropertySearchCriteria criteria, CancellationToken cancellationToken)
    {
        var matching = database.Properties.AsNoTracking().Where(criteria.ToFilter());

        var total = await matching.CountAsync(cancellationToken);
        var page = await BuildPageQuery(criteria).ToListAsync(cancellationToken);

        return new PagedResult<RealEstateProperty>(page, total);
    }

    /// <summary>The query for one page; internal so a test can check that EF Core translates it to SQL.</summary>
    internal IQueryable<RealEstateProperty> BuildPageQuery(PropertySearchCriteria criteria) =>
        criteria.ApplyOrder(database.Properties.AsNoTracking().Where(criteria.ToFilter()))
            .Skip(criteria.Skip)
            .Take(PropertySearchCriteria.PageSize)
            .Include(property => property.Images)
            .AsSplitQuery();

    public void Add(RealEstateProperty property) => database.Properties.Add(property);

    public void Remove(RealEstateProperty property) => database.Properties.Remove(property);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // xmin changed between reading and saving: another request (or an event) got there first.
            throw new PropertyConcurrencyException(exception);
        }
    }
}
