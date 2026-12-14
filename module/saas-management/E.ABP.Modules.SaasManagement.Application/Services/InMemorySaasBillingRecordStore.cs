using System.Collections.Concurrent;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;

namespace E.ABP.Modules.SaasManagement.Application.Services;

public class InMemorySaasBillingRecordStore : ISaasBillingRecordStore
{
    private readonly ConcurrentDictionary<Guid, SaasBillingRecord> _entities = new();

    public Task AddAsync(SaasBillingRecord entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SaasBillingRecord>> GetListAsync(Guid? tenantId = null)
    {
        IEnumerable<SaasBillingRecord> query = _entities.Values;
        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId.Value);
        }

        var items = query.OrderByDescending(x => x.CreationTime).ToList();
        return Task.FromResult((IReadOnlyList<SaasBillingRecord>)items);
    }
}
