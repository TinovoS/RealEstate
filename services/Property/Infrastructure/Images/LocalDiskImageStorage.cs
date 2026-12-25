using Microsoft.Extensions.Options;
using Property.Core.Interfaces;

namespace Property.Infrastructure.Images;

/// <summary>
/// Keeps image files in a folder (<c>ImageStorage:RootPath</c>); in Docker that folder is a volume.
/// Keys come from <see cref="Core.Entities.PropertyImage.StorageKey"/> (two GUIDs and an extension), and the full path
/// is checked to stay inside the folder, so a key can never reach other files.
/// </summary>
internal sealed class LocalDiskImageStorage(IOptions<ImageStorageOptions> options) : IImageStorage
{
    private readonly string root = Path.GetFullPath(options.Value.RootPath);

    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        var path = PathFor(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        var path = PathFor(key);

        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        File.Delete(PathFor(key));
        return Task.CompletedTask;
    }

    private string PathFor(string key)
    {
        var path = Path.GetFullPath(Path.Combine(root, key));

        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The key leaves the image folder.", nameof(key));
        }

        return path;
    }
}
