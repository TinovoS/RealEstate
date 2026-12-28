using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sales.Core;
using Sales.Core.Exceptions;

namespace Sales.Infrastructure.PostgreSql.Repositories;

/// <summary>Base of every PostgreSQL repository. It implements <see cref="IRepository{T}"/> once for all entities.</summary>
public abstract class Repository<T>(SalesDbContext salesDbContext) : IRepository<T>
    where T : class
{
    /// <summary>Database context of the current request.</summary>
    protected SalesDbContext SalesDbContext { get; } = salesDbContext;

    /// <summary>Message when a unique value is taken.</summary>
    protected abstract string DuplicateMessage { get; }

    /// <inheritdoc />
    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Set<T>().FindAsync([id], cancellationToken);
    }

    /// <inheritdoc />
    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        SalesDbContext.Set<T>().Add(entity);

        try
        {
            await SalesDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            SalesDbContext.Entry(entity).State = EntityState.Detached;
            throw new ConflictException(DuplicateMessage);
        }

        return entity;
    }
}
