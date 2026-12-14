using E.ABP.Modules.SaasManagement.Domain.Models;

namespace E.ABP.Modules.SaasManagement.Domain.Repositories;

public interface ITenantSubscriptionStore
{
    Task UpsertAsync(TenantSubscription entity);

    Task<TenantSubscription?> FindByTenantIdAsync(Guid tenantId);

    Task<IReadOnlyList<TenantSubscription>> GetListAsync(Guid? tenantId = null);
}
