using E.ABP.Modules.TenantManagement.Domain.Models;

namespace E.ABP.Modules.TenantManagement.Domain.Repositories;

public interface ITenantRuntimeOptionStore
{
    Task<IReadOnlyList<TenantRuntimeOption>> GetListAsync(Guid tenantId, string? optionGroup = null, bool? isEnabled = null);

    Task<TenantRuntimeOption?> FindByIdAsync(Guid id);

    Task<TenantRuntimeOption?> FindByTenantAndKeyAsync(Guid tenantId, string optionGroup, string optionKey);

    Task<TenantRuntimeOption> InsertAsync(TenantRuntimeOption entity);

    Task<TenantRuntimeOption> UpdateAsync(TenantRuntimeOption entity);

    Task DeleteAsync(Guid id);
}
