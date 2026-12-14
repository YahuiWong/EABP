using E.ABP.Modules.FileManagement.Application.Options;
using E.ABP.Framework.BlobStoring;
using Microsoft.Extensions.Options;

namespace E.ABP.Modules.FileManagement.Application.Providers;

public class LocalBlobProvider : IBlobProvider
{
    private readonly string _rootPath;

    public LocalBlobProvider(IOptions<LocalBlobOptions> options)
    {
        _rootPath = options.Value.RootPath;
    }

    public string Name => "local";

    public async Task SaveAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(_rootPath, blobName);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fs, cancellationToken);
    }

    public Task<Stream?> GetAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(_rootPath, blobName);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(_rootPath, blobName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }
}
