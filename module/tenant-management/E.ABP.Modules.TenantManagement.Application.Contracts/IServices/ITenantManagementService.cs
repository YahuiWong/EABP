using E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.TenantManagement.Application.Contracts.IServices;

public interface ITenantManagementService : IApplicationService, IRemoteService
{
    Task<PagedResultDto<TenantGetListOutputDto>> GetListAsync(TenantGetListInputVo input);

    Task<TenantGetOutputDto?> GetAsync(Guid id);

    Task<TenantGetOutputDto?> GetCurrentAsync();

    Task<TenantGetOutputDto> CreateAsync(TenantCreateInputVo input);

    Task<TenantGetOutputDto> UpdateAsync(Guid id, TenantUpdateInputVo input);

    Task DeleteAsync(Guid id);

    Task<TenantStatisticsOutputDto> GetStatisticsAsync();

    Task<List<TenantConnectionConfigGetOutputDto>> GetConnectionConfigListAsync(TenantConnectionConfigGetListInputVo input);

    Task<TenantConnectionConfigGetOutputDto?> GetConnectionConfigAsync(Guid id);

    Task<TenantConnectionConfigGetOutputDto> CreateConnectionConfigAsync(TenantConnectionConfigCreateInputVo input);

    Task<TenantConnectionConfigGetOutputDto> UpdateConnectionConfigAsync(Guid id, TenantConnectionConfigUpdateInputVo input);

    Task DeleteConnectionConfigAsync(Guid id);

    Task<TenantConnectionValidationOutputDto> ValidateConnectionConfigAsync(Guid tenantId, string serviceName, string connectionName = "Default");

    Task<List<TenantRuntimeOptionGetOutputDto>> GetRuntimeOptionListAsync(TenantRuntimeOptionGetListInputVo input);

    Task<TenantRuntimeOptionGetOutputDto?> GetRuntimeOptionAsync(Guid id);

    Task<TenantRuntimeOptionGetOutputDto> CreateRuntimeOptionAsync(TenantRuntimeOptionCreateInputVo input);

    Task<TenantRuntimeOptionGetOutputDto> UpdateRuntimeOptionAsync(Guid id, TenantRuntimeOptionUpdateInputVo input);

    Task DeleteRuntimeOptionAsync(Guid id);

    Task<TenantDbMigrationRequestOutputDto> RequestDbMigrationAsync(TenantDbMigrationRequestInputVo input);

    Task<PagedResultDto<TenantDbMigrationSyncRecordGetOutputDto>> GetDbMigrationSyncRecordListAsync(TenantDbMigrationSyncRecordGetListInputVo input);

    Task<TenantDbMigrationSyncRecordGetOutputDto?> GetDbMigrationSyncRecordAsync(Guid id);

    Task<TenantDbMigrationRequestOutputDto> RetryDbMigrationAsync(TenantDbMigrationRetryInputVo input);
}
