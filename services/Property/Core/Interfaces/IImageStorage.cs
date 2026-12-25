namespace Property.Core.Interfaces;

/// <summary>Keeps image files outside the database (on disk or a Docker volume).</summary>
public interface IImageStorage
{
    /// <summary>Writes the file under this key, replacing any file with the same key.</summary>
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken);

    /// <summary>Opens the file for reading, or returns <c>null</c> when it does not exist.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes the file; does nothing when it does not exist.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
