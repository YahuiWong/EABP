using System.Collections.Concurrent;
using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.Domain.Repositories;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public class InMemorySagaStateStore : ISagaStateStore
{
    private readonly ConcurrentDictionary<Guid, SagaInstance> _states = new();

    public Task<SagaInstance?> FindAsync(Guid sagaId, CancellationToken cancellationToken = default)
    {
        _states.TryGetValue(sagaId, out var instance);
        return Task.FromResult(instance);
    }

    public Task UpsertAsync(SagaInstance instance, CancellationToken cancellationToken = default)
    {
        _states[instance.SagaId] = instance;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SagaInstance>> GetLatestAsync(int maxResultCount = 20, CancellationToken cancellationToken = default)
    {
        var result = _states.Values
            .OrderByDescending(x => x.LastModificationTime)
            .Take(Math.Clamp(maxResultCount, 1, 200))
            .ToList();

        return Task.FromResult((IReadOnlyList<SagaInstance>)result);
    }
}
