using System.Collections.Concurrent;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;

namespace E.ABP.Modules.SaasManagement.Application.Services;

public class InMemoryTenantUsageStore : ITenantUsageStore
{
    private readonly ConcurrentDictionary<Guid, TenantUsage> _entities = new();

    public Task UpsertAsync(TenantUsage entity)
    {
        _entities[entity.TenantId] = entity;
        return Task.CompletedTask;
    }

    public Task<TenantUsage?> FindByTenantIdAsync(Guid tenantId)
    {
        _entities.TryGetValue(tenantId, out var entity);
        return Task.FromResult(entity);
    }
}
