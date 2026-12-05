using Identity.Core;
using Identity.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Identity.Infrastructure.PostgreSql.Repositories;

/// <summary>Base of every PostgreSQL repository. It implements <see cref="IRepository{T}"/> once for all entities.</summary>
public abstract class Repository<T>(AuthenticationDbContext authenticationDbContext) : IRepository<T>
    where T : class
{
    /// <summary>Database context of the current request.</summary>
    protected AuthenticationDbContext AuthenticationDbContext { get; } = authenticationDbContext;

    /// <summary>Client message when a unique value is taken.</summary>
    protected abstract string DuplicateMessage { get; }

    /// <summary>Client message when the entity changed at the same time.</summary>
    protected abstract string ConcurrentChangeMessage { get; }

    /// <inheritdoc />
    public async Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await AuthenticationDbContext.Set<T>().FindAsync([id], cancellationToken);
    }

    /// <inheritdoc />
    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        AuthenticationDbContext.Set<T>().Add(entity);

        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (ConflictException)
        {
            AuthenticationDbContext.Entry(entity).State = EntityState.Detached;
            throw;
        }

        return entity;
    }

    /// <inheritdoc />
    public async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (AuthenticationDbContext.Entry(entity).State == EntityState.Detached)
        {
            AuthenticationDbContext.Set<T>().Update(entity);
        }

        await SaveChangesAsync(cancellationToken);

        return entity;
    }

    /// <summary>Saves, and turns a concurrency conflict or a unique violation into <see cref="ConflictException"/>.</summary>
    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await AuthenticationDbContext.SaveChangesAsync(cancellationToken);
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
