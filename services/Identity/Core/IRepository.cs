namespace Identity.Core;

/// <summary>Base of every repository interface.</summary>
public interface IRepository<T> where T : class
{
    /// <summary>Returns null when the entity does not exist.</summary>
    Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Stores a new entity. Throws <see cref="Exceptions.ConflictException"/> when a unique value is taken.</summary>
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>Saves the entity's changes. Throws <see cref="Exceptions.ConflictException"/> when it changed at the same time or a unique value is taken.</summary>
    Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);
}
