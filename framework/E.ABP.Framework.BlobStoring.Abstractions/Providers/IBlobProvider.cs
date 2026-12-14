namespace E.ABP.Framework.BlobStoring;

public interface IBlobProvider
{
    string Name { get; }

    Task SaveAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default);

    Task<Stream?> GetAsync(string blobName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string blobName, CancellationToken cancellationToken = default);
}
