using System.Collections.Concurrent;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;

namespace E.ABP.Modules.SaasManagement.Application.Services;

public class InMemoryTenantSubscriptionStore : ITenantSubscriptionStore
{
    private readonly ConcurrentDictionary<Guid, TenantSubscription> _entities = new();

    public Task UpsertAsync(TenantSubscription entity)
    {
        _entities[entity.TenantId] = entity;
        return Task.CompletedTask;
    }

    public Task<TenantSubscription?> FindByTenantIdAsync(Guid tenantId)
    {
        _entities.TryGetValue(tenantId, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<TenantSubscription>> GetListAsync(Guid? tenantId = null)
    {
        IEnumerable<TenantSubscription> query = _entities.Values;

        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId.Value);
        }

        var items = query.OrderByDescending(x => x.LastModificationTime).ToList();
        return Task.FromResult((IReadOnlyList<TenantSubscription>)items);
    }
}
