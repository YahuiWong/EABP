using System.Collections.Concurrent;
using E.ABP.Framework.BlobStoring;

namespace E.ABP.Modules.FileManagement.Application.Providers;

public class InMemoryBlobProvider : IBlobProvider
{
    private readonly ConcurrentDictionary<string, byte[]> _store = new(StringComparer.OrdinalIgnoreCase);

    public string Name => "in-memory";

    public async Task SaveAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, cancellationToken);
        _store[blobName] = ms.ToArray();
    }

    public Task<Stream?> GetAsync(string blobName, CancellationToken cancellationToken = default)
    {
        if (!_store.TryGetValue(blobName, out var data))
        {
            return Task.FromResult<Stream?>(null);
        }

        return Task.FromResult<Stream?>(new MemoryStream(data, writable: false));
    }

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        _store.TryRemove(blobName, out _);
        return Task.CompletedTask;
    }
}
