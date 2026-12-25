using Brokerage.Core.Entities;
using Brokerage.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Brokerage.Infrastructure.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IOpenPropertyRepository"/>.</summary>
internal sealed class OpenPropertyRepository(BrokerageDbContext database) : IOpenPropertyRepository
{
    public Task<OpenProperty?> GetByIdAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        database.OpenProperties.FirstOrDefaultAsync(p => p.PropertyId == propertyId, cancellationToken);

    public async Task<IReadOnlyList<OpenProperty>> ListByIdsAsync(
        IReadOnlyCollection<Guid> propertyIds, CancellationToken cancellationToken = default) =>
        await database.OpenProperties.Where(p => propertyIds.Contains(p.PropertyId)).ToListAsync(cancellationToken);

    public async Task<bool> AddIfNewAsync(OpenProperty property, CancellationToken cancellationToken = default)
    {
        if (await database.OpenProperties.AnyAsync(p => p.PropertyId == property.PropertyId, cancellationToken))
        {
            return false;
        }

        database.OpenProperties.Add(property);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two deliveries of the same event at the same moment: the other one saved it first.
            database.Entry(property).State = EntityState.Detached;
            return false;
        }
    }
}
