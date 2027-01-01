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

    /// <summary>Message when the entity changed at the same time.</summary>
    protected abstract string ConcurrentChangeMessage { get; }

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
            await SaveChangesAsync(cancellationToken);
        }
        catch (ConflictException)
        {
            SalesDbContext.Entry(entity).State = EntityState.Detached;
            throw;
        }

        return entity;
    }

    /// <inheritdoc />
    public async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (SalesDbContext.Entry(entity).State == EntityState.Detached)
        {
            SalesDbContext.Set<T>().Update(entity);
        }

        await SaveChangesAsync(cancellationToken);

        return entity;
    }

    /// <summary>Saves, and turns a concurrency conflict or a unique violation into <see cref="ConflictException"/>.</summary>
    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SalesDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(ConcurrentChangeMessage);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException(DuplicateMessage);
        }
    }
}
