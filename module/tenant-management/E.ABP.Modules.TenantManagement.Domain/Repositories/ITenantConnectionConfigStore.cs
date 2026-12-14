using E.ABP.Modules.TenantManagement.Domain.Models;

namespace E.ABP.Modules.TenantManagement.Domain.Repositories;

public interface ITenantConnectionConfigStore
{
    Task<IReadOnlyList<TenantConnectionConfig>> GetListAsync(
        Guid tenantId,
        string? serviceName = null,
        string? connectionName = null,
        bool? isEnabled = null);

    Task<TenantConnectionConfig?> FindByIdAsync(Guid id);

    Task<TenantConnectionConfig?> FindByTenantAndNameAsync(Guid tenantId, string connectionName, string? serviceName = null);

    Task<TenantConnectionConfig> InsertAsync(TenantConnectionConfig entity);

    Task<TenantConnectionConfig> UpdateAsync(TenantConnectionConfig entity);

    Task DeleteAsync(Guid id);
}
