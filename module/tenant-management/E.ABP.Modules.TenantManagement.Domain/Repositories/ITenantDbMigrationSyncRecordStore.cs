using E.ABP.Modules.TenantManagement.Domain.Models;

namespace E.ABP.Modules.TenantManagement.Domain.Repositories;

public interface ITenantDbMigrationSyncRecordStore
{
    Task<int> GetCountAsync(Guid? tenantId, string? serviceName, string? status);

    Task<IReadOnlyList<TenantDbMigrationSyncRecord>> GetListAsync(
        Guid? tenantId,
        string? serviceName,
        string? status,
        int skipCount,
        int maxResultCount);

    Task<TenantDbMigrationSyncRecord?> FindByIdAsync(Guid id);

    Task<TenantDbMigrationSyncRecord?> FindByRequestAndServiceAsync(Guid requestId, string serviceName);

    Task<TenantDbMigrationSyncRecord> InsertAsync(TenantDbMigrationSyncRecord entity);

    Task<TenantDbMigrationSyncRecord> UpdateAsync(TenantDbMigrationSyncRecord entity);
}
