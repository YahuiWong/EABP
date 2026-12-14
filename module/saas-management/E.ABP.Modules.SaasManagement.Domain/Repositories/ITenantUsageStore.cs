using E.ABP.Modules.SaasManagement.Domain.Models;

namespace E.ABP.Modules.SaasManagement.Domain.Repositories;

public interface ITenantUsageStore
{
    Task UpsertAsync(TenantUsage entity);

    Task<TenantUsage?> FindByTenantIdAsync(Guid tenantId);
}
