using System.Collections.Concurrent;
using E.ABP.Modules.FileManagement.Domain.Models;
using E.ABP.Modules.FileManagement.Domain.Repositories;

namespace E.ABP.Modules.FileManagement.Application.Services;

public class InMemoryFileMetadataStore : IFileMetadataStore
{
    private readonly ConcurrentDictionary<Guid, FileObjectMetadata> _store = new();

    public Task AddAsync(FileObjectMetadata metadata)
    {
        _store[metadata.Id] = metadata;
        return Task.CompletedTask;
    }

    public Task<FileObjectMetadata?> GetAsync(Guid id)
    {
        _store.TryGetValue(id, out var metadata);
        return Task.FromResult(metadata);
    }

    public Task DeleteAsync(Guid id)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
