using E.ABP.Modules.TenantManagement.Domain.Models;

namespace E.ABP.Modules.TenantManagement.Domain.Repositories;

public interface ITenantStore
{
    Task<IReadOnlyList<TenantProfile>> GetListAsync(string? name, bool? isActive, int skipCount, int maxResultCount);

    Task<int> GetCountAsync(string? name, bool? isActive);

    Task<TenantProfile?> FindByIdAsync(Guid id);

    Task<TenantProfile?> FindByNameAsync(string name);

    Task<TenantProfile> InsertAsync(TenantProfile entity);

    Task<TenantProfile> UpdateAsync(TenantProfile entity);

    Task DeleteAsync(Guid id);
}
