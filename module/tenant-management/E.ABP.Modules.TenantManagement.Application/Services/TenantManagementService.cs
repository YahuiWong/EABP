using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;
using E.ABP.Modules.TenantManagement.Application.Contracts.IServices;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Shared.Constants;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.EventBus;
using Volo.Abp.MultiTenancy;
using System.Text.Json;
using SqlSugar;
using TenantConnectionConfigStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantConnectionConfigStore;
using TenantDbMigrationSyncRecordStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantDbMigrationSyncRecordStore;
using TenantProfileStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantStore;
using TenantRuntimeOptionStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantRuntimeOptionStore;

namespace E.ABP.Modules.TenantManagement.Application.Services;

public class TenantManagementService : ApplicationService, ITenantManagementService
{
    private static readonly TimeSpan PendingRetryWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RunningRetryWindow = TimeSpan.FromMinutes(30);

    private readonly ICurrentTenant _currentTenant;
    private readonly TenantProfileStore _tenantStore;
    private readonly TenantConnectionConfigStore _tenantConnectionConfigStore;
    private readonly TenantRuntimeOptionStore _tenantRuntimeOptionStore;
    private readonly TenantDbMigrationSyncRecordStore _tenantDbMigrationSyncRecordStore;
    private readonly ITenantRuntimeConfigProvider _tenantRuntimeConfigProvider;
    private readonly IEabpEventPublisher _eventPublisher;

    public TenantManagementService(
        ICurrentTenant currentTenant,
        TenantProfileStore tenantStore,
        TenantConnectionConfigStore tenantConnectionConfigStore,
        TenantRuntimeOptionStore tenantRuntimeOptionStore,
        TenantDbMigrationSyncRecordStore tenantDbMigrationSyncRecordStore,
        ITenantRuntimeConfigProvider tenantRuntimeConfigProvider,
        IEabpEventPublisher eventPublisher)
    {
        _currentTenant = currentTenant;
        _tenantStore = tenantStore;
        _tenantConnectionConfigStore = tenantConnectionConfigStore;
        _tenantRuntimeOptionStore = tenantRuntimeOptionStore;
        _tenantDbMigrationSyncRecordStore = tenantDbMigrationSyncRecordStore;
        _tenantRuntimeConfigProvider = tenantRuntimeConfigProvider;
        _eventPublisher = eventPublisher;
    }

    [HttpGet]
    [Route("tenant-management")]
    public async Task<PagedResultDto<TenantGetListOutputDto>> GetListAsync(TenantGetListInputVo input)
    {
        var skipCount = NormalizeSkipCount(input.SkipCount, input.MaxResultCount);
        var total = await _tenantStore.GetCountAsync(input.Name, input.IsActive);
        var items = await _tenantStore.GetListAsync(input.Name, input.IsActive, skipCount, input.MaxResultCount);

        return new PagedResultDto<TenantGetListOutputDto>(
            total,
            items.Select(MapToListOutput).ToList()
        );
    }

    [HttpGet]
    [Route("tenant-management/{id}")]
    public async Task<TenantGetOutputDto?> GetAsync(Guid id)
    {
        var entity = await _tenantStore.FindByIdAsync(id);
        return entity is null ? null : MapToOutput(entity);
    }

    [HttpGet]
    [Route("tenant-management/current")]
    public async Task<TenantGetOutputDto?> GetCurrentAsync()
    {
        if (!_currentTenant.IsAvailable || _currentTenant.Id is null)
        {
            return null;
        }

        var entity = await _tenantStore.FindByIdAsync(_currentTenant.Id.Value);
        if (entity is not null)
        {
            return MapToOutput(entity);
        }

        return new TenantGetOutputDto
        {
            Id = _currentTenant.Id.Value,
            Name = _currentTenant.Name ?? string.Empty,
            IsActive = true,
            CreationTime = DateTime.UtcNow
        };
    }

    [HttpPost]
    [Route("tenant-management")]
    public async Task<TenantGetOutputDto> CreateAsync(TenantCreateInputVo input)
    {
        EnsureNameIsValid(input.Name);
        await EnsureNameNotExistsAsync(input.Name);

        var entity = new TenantProfile
        {
            Id = Guid.NewGuid(),
            Name = input.Name.Trim(),
            IsActive = input.IsActive,
            Description = NormalizeDescription(input.Description),
            CreationTime = DateTime.UtcNow
        };

        var created = await _tenantStore.InsertAsync(entity);
        return MapToOutput(created);
    }

    [HttpPut]
    [Route("tenant-management/{id}")]
    public async Task<TenantGetOutputDto> UpdateAsync(Guid id, TenantUpdateInputVo input)
    {
        EnsureNameIsValid(input.Name);

        var entity = await _tenantStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Tenant not found: {id}");
        }

        var sameNameEntity = await _tenantStore.FindByNameAsync(input.Name);
        if (sameNameEntity is not null && sameNameEntity.Id != id)
        {
            throw new UserFriendlyException($"Tenant name already exists: {input.Name}");
        }

        entity.Name = input.Name.Trim();
        entity.IsActive = input.IsActive;
        entity.Description = NormalizeDescription(input.Description);
        entity.LastModificationTime = DateTime.UtcNow;

        var updated = await _tenantStore.UpdateAsync(entity);
        return MapToOutput(updated);
    }

    [HttpDelete]
    [Route("tenant-management/{id}")]
    public Task DeleteAsync(Guid id)
    {
        return _tenantStore.DeleteAsync(id);
    }

    [HttpGet]
    [Route("tenant-management/statistics")]
    public async Task<TenantStatisticsOutputDto> GetStatisticsAsync()
    {
        var totalCount = await _tenantStore.GetCountAsync(null, null);
        var activeCount = await _tenantStore.GetCountAsync(null, true);

        return new TenantStatisticsOutputDto
        {
            TotalCount = totalCount,
            ActiveCount = activeCount
        };
    }

    [HttpGet]
    [Route("tenant-management/connection-config")]
    public async Task<List<TenantConnectionConfigGetOutputDto>> GetConnectionConfigListAsync(TenantConnectionConfigGetListInputVo input)
    {
        var entities = await _tenantConnectionConfigStore.GetListAsync(
            input.TenantId,
            input.ServiceName,
            input.ConnectionName,
            input.IsEnabled);
        return entities.Select(MapToOutput).ToList();
    }

    [HttpGet]
    [Route("tenant-management/connection-config/{id}")]
    public async Task<TenantConnectionConfigGetOutputDto?> GetConnectionConfigAsync(Guid id)
    {
        var entity = await _tenantConnectionConfigStore.FindByIdAsync(id);
        return entity is null ? null : MapToOutput(entity);
    }

    [HttpPost]
    [Route("tenant-management/connection-config")]
    public async Task<TenantConnectionConfigGetOutputDto> CreateConnectionConfigAsync(TenantConnectionConfigCreateInputVo input)
    {
        EnsureServiceNameIsValid(input.ServiceName);
        EnsureConnectionNameIsValid(input.ConnectionName);
        EnsureConnectionStringIsValid(input.ConnectionString);
        EnsureDbTypeIsValid(input.DbType);

        var normalizedServiceName = NormalizeServiceName(input.ServiceName);
        var existing = await _tenantConnectionConfigStore.FindByTenantAndNameAsync(input.TenantId, input.ConnectionName, normalizedServiceName);
        if (existing is not null)
        {
            throw new UserFriendlyException($"Connection name already exists in tenant service scope: {normalizedServiceName ?? "global"}:{input.ConnectionName}");
        }

        var entity = new TenantConnectionConfig
        {
            Id = Guid.NewGuid(),
            TenantId = input.TenantId,
            ServiceName = normalizedServiceName,
            ConnectionName = input.ConnectionName.Trim(),
            ConnectionString = input.ConnectionString.Trim(),
            DbType = NormalizeDbType(input.DbType),
            IsEnabled = input.IsEnabled,
            Description = NormalizeDescription(input.Description),
            CreationTime = DateTime.UtcNow
        };

        var created = await _tenantConnectionConfigStore.InsertAsync(entity);
        await PublishTenantRuntimeConfigChangedAsync(created.TenantId, "connection-config-created");
        return MapToOutput(created);
    }

    [HttpPut]
    [Route("tenant-management/connection-config/{id}")]
    public async Task<TenantConnectionConfigGetOutputDto> UpdateConnectionConfigAsync(Guid id, TenantConnectionConfigUpdateInputVo input)
    {
        EnsureServiceNameIsValid(input.ServiceName);
        EnsureConnectionNameIsValid(input.ConnectionName);
        EnsureConnectionStringIsValid(input.ConnectionString);
        EnsureDbTypeIsValid(input.DbType);

        var entity = await _tenantConnectionConfigStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Tenant connection config not found: {id}");
        }

        var normalizedServiceName = NormalizeServiceName(input.ServiceName);
        var duplicated = await _tenantConnectionConfigStore.FindByTenantAndNameAsync(entity.TenantId, input.ConnectionName, normalizedServiceName);
        if (duplicated is not null && duplicated.Id != id)
        {
            throw new UserFriendlyException($"Connection name already exists in tenant service scope: {normalizedServiceName ?? "global"}:{input.ConnectionName}");
        }

        entity.ServiceName = normalizedServiceName;
        entity.ConnectionName = input.ConnectionName.Trim();
        entity.ConnectionString = input.ConnectionString.Trim();
        entity.DbType = NormalizeDbType(input.DbType);
        entity.IsEnabled = input.IsEnabled;
        entity.Description = NormalizeDescription(input.Description);
        entity.LastModificationTime = DateTime.UtcNow;

        var updated = await _tenantConnectionConfigStore.UpdateAsync(entity);
        await PublishTenantRuntimeConfigChangedAsync(updated.TenantId, "connection-config-updated");
        return MapToOutput(updated);
    }

    [HttpDelete]
    [Route("tenant-management/connection-config/{id}")]
    public async Task DeleteConnectionConfigAsync(Guid id)
    {
        var entity = await _tenantConnectionConfigStore.FindByIdAsync(id);
        if (entity is null)
        {
            return;
        }

        await _tenantConnectionConfigStore.DeleteAsync(id);
        await PublishTenantRuntimeConfigChangedAsync(entity.TenantId, "connection-config-deleted");
    }

    [HttpGet]
    [Route("tenant-management/connection-config/validate")]
    public async Task<TenantConnectionValidationOutputDto> ValidateConnectionConfigAsync(Guid tenantId, string serviceName, string connectionName = "Default")
    {
        EnsureServiceNameRequired(serviceName);
        EnsureConnectionNameIsValid(connectionName);

        var tenant = await _tenantStore.FindByIdAsync(tenantId);
        if (tenant is null)
        {
            throw new UserFriendlyException($"Tenant not found: {tenantId}");
        }

        var snapshot = await _tenantRuntimeConfigProvider.GetAsync(tenantId, tenant.Name);
        var resolved = snapshot.GetConnectionOrDefault(serviceName, connectionName);
        var result = new TenantConnectionValidationOutputDto
        {
            ServiceName = serviceName,
            ConnectionName = resolved.Name,
            DbType = resolved.DbType.ToString()
        };

        try
        {
            var db = new SqlSugarClient(new ConnectionConfig
            {
                ConfigId = resolved.Name,
                ConnectionString = resolved.ConnectionString,
                DbType = resolved.DbType,
                IsAutoCloseConnection = true
            });
            await db.Ado.GetScalarAsync("select 1");
            result.IsValid = true;
            result.Message = "连接校验成功。";
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.Message = ex.Message;
        }

        return result;
    }

    [HttpGet]
    [Route("tenant-management/runtime-option")]
    public async Task<List<TenantRuntimeOptionGetOutputDto>> GetRuntimeOptionListAsync(TenantRuntimeOptionGetListInputVo input)
    {
        var entities = await _tenantRuntimeOptionStore.GetListAsync(input.TenantId, input.OptionGroup, input.IsEnabled);
        return entities.Select(MapToOutput).ToList();
    }

    [HttpGet]
    [Route("tenant-management/runtime-option/{id}")]
    public async Task<TenantRuntimeOptionGetOutputDto?> GetRuntimeOptionAsync(Guid id)
    {
        var entity = await _tenantRuntimeOptionStore.FindByIdAsync(id);
        return entity is null ? null : MapToOutput(entity);
    }

    [HttpPost]
    [Route("tenant-management/runtime-option")]
    public async Task<TenantRuntimeOptionGetOutputDto> CreateRuntimeOptionAsync(TenantRuntimeOptionCreateInputVo input)
    {
        EnsureRuntimeOptionInputIsValid(input.OptionGroup, input.OptionKey, input.OptionValue);

        var existing = await _tenantRuntimeOptionStore.FindByTenantAndKeyAsync(
            input.TenantId,
            input.OptionGroup,
            input.OptionKey);
        if (existing is not null)
        {
            throw new UserFriendlyException($"Runtime option already exists: {input.OptionGroup}:{input.OptionKey}");
        }

        var entity = new TenantRuntimeOption
        {
            Id = Guid.NewGuid(),
            TenantId = input.TenantId,
            OptionGroup = NormalizeOptionGroup(input.OptionGroup),
            OptionKey = input.OptionKey.Trim(),
            OptionValue = input.OptionValue.Trim(),
            IsEnabled = input.IsEnabled,
            Description = NormalizeDescription(input.Description),
            CreationTime = DateTime.UtcNow
        };

        var created = await _tenantRuntimeOptionStore.InsertAsync(entity);
        await PublishTenantRuntimeConfigChangedAsync(created.TenantId, "runtime-option-created");
        return MapToOutput(created);
    }

    [HttpPut]
    [Route("tenant-management/runtime-option/{id}")]
    public async Task<TenantRuntimeOptionGetOutputDto> UpdateRuntimeOptionAsync(Guid id, TenantRuntimeOptionUpdateInputVo input)
    {
        EnsureRuntimeOptionInputIsValid(input.OptionGroup, input.OptionKey, input.OptionValue);

        var entity = await _tenantRuntimeOptionStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Tenant runtime option not found: {id}");
        }

        var duplicated = await _tenantRuntimeOptionStore.FindByTenantAndKeyAsync(entity.TenantId, input.OptionGroup, input.OptionKey);
        if (duplicated is not null && duplicated.Id != id)
        {
            throw new UserFriendlyException($"Runtime option already exists: {input.OptionGroup}:{input.OptionKey}");
        }

        entity.OptionGroup = NormalizeOptionGroup(input.OptionGroup);
        entity.OptionKey = input.OptionKey.Trim();
        entity.OptionValue = input.OptionValue.Trim();
        entity.IsEnabled = input.IsEnabled;
        entity.Description = NormalizeDescription(input.Description);
        entity.LastModificationTime = DateTime.UtcNow;

        var updated = await _tenantRuntimeOptionStore.UpdateAsync(entity);
        await PublishTenantRuntimeConfigChangedAsync(updated.TenantId, "runtime-option-updated");
        return MapToOutput(updated);
    }

    [HttpDelete]
    [Route("tenant-management/runtime-option/{id}")]
    public async Task DeleteRuntimeOptionAsync(Guid id)
    {
        var entity = await _tenantRuntimeOptionStore.FindByIdAsync(id);
        if (entity is null)
        {
            return;
        }

        await _tenantRuntimeOptionStore.DeleteAsync(id);
        await PublishTenantRuntimeConfigChangedAsync(entity.TenantId, "runtime-option-deleted");
    }

    [HttpPost]
    [Route("tenant-management/db-migration/request")]
    public async Task<TenantDbMigrationRequestOutputDto> RequestDbMigrationAsync(TenantDbMigrationRequestInputVo input)
    {
        if (input.TenantId == Guid.Empty)
        {
            throw new UserFriendlyException("TenantId cannot be empty.");
        }

        EnsureServiceNameRequired(input.ServiceName);
        EnsureMigrationModeIsValid(input.Mode);

        var normalizedMode = NormalizeMigrationMode(input.Mode);
        var normalizedServiceName = NormalizeServiceName(input.ServiceName) ?? string.Empty;
        var normalizedModules = NormalizeModuleNames(input.ModuleNames);
        var normalizedTargetVersion = NormalizeTargetVersion(input.TargetVersion);
        var triggeredBy = GetCurrentUserName();
        var requestId = Guid.NewGuid();
        var requestedAt = DateTimeOffset.UtcNow;

        var record = await _tenantDbMigrationSyncRecordStore.InsertAsync(new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            TenantId = input.TenantId,
            ServiceName = normalizedServiceName,
            Mode = normalizedMode,
            ModuleNamesJson = SerializeModuleNames(normalizedModules),
            TargetVersion = normalizedTargetVersion,
            Status = TenantDbMigrationSyncStatus.Pending,
            RetryCount = 0,
            TriggeredBy = triggeredBy,
            RequestedAt = requestedAt.UtcDateTime,
            LastStage = "Requested",
            LastMessage = "Migration request accepted.",
            LastModificationTime = DateTime.UtcNow
        });

        await PublishDbMigrationRequestedEventAsync(
            requestId,
            input.TenantId,
            normalizedServiceName,
            normalizedMode,
            normalizedModules,
            normalizedTargetVersion,
            requestedAt,
            triggeredBy);

        return MapToDbMigrationRequestOutput(record);
    }

    [HttpGet]
    [Route("tenant-management/db-migration/sync-records")]
    public async Task<PagedResultDto<TenantDbMigrationSyncRecordGetOutputDto>> GetDbMigrationSyncRecordListAsync(TenantDbMigrationSyncRecordGetListInputVo input)
    {
        var normalizedServiceName = NormalizeServiceName(input.ServiceName);
        var normalizedStatus = NormalizeMigrationStatus(input.Status);
        var skipCount = NormalizeSkipCount(input.SkipCount, input.MaxResultCount);

        var total = await _tenantDbMigrationSyncRecordStore.GetCountAsync(
            input.TenantId,
            normalizedServiceName,
            normalizedStatus);
        var items = await _tenantDbMigrationSyncRecordStore.GetListAsync(
            input.TenantId,
            normalizedServiceName,
            normalizedStatus,
            skipCount,
            input.MaxResultCount);

        return new PagedResultDto<TenantDbMigrationSyncRecordGetOutputDto>(
            total,
            items.Select(MapToOutput).ToList());
    }

    [HttpGet]
    [Route("tenant-management/db-migration/sync-record/{id}")]
    public async Task<TenantDbMigrationSyncRecordGetOutputDto?> GetDbMigrationSyncRecordAsync(Guid id)
    {
        var entity = await _tenantDbMigrationSyncRecordStore.FindByIdAsync(id);
        return entity is null ? null : MapToOutput(entity);
    }

    [HttpPost]
    [Route("tenant-management/db-migration/retry")]
    public async Task<TenantDbMigrationRequestOutputDto> RetryDbMigrationAsync(TenantDbMigrationRetryInputVo input)
    {
        var source = await _tenantDbMigrationSyncRecordStore.FindByIdAsync(input.SyncRecordId);
        if (source is null)
        {
            throw new UserFriendlyException($"Db migration sync record not found: {input.SyncRecordId}");
        }

        if (!CanRetry(source, input.Force))
        {
            throw new UserFriendlyException(
                $"Sync record status [{source.Status}] is not retryable. " +
                "Retry is allowed for Failed, or stale Pending/Running records.");
        }

        var newRequestId = Guid.NewGuid();
        var requestedAt = DateTimeOffset.UtcNow;
        var normalizedModules = DeserializeModuleNames(source.ModuleNamesJson);
        var normalizedServiceName = NormalizeServiceName(source.ServiceName) ?? string.Empty;
        var normalizedMode = NormalizeMigrationMode(source.Mode);
        var triggeredBy = GetCurrentUserName();

        var retryRecord = await _tenantDbMigrationSyncRecordStore.InsertAsync(new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = newRequestId,
            TenantId = source.TenantId,
            ServiceName = normalizedServiceName,
            Mode = normalizedMode,
            ModuleNamesJson = SerializeModuleNames(normalizedModules),
            TargetVersion = source.TargetVersion,
            Status = TenantDbMigrationSyncStatus.Pending,
            RetryCount = source.RetryCount + 1,
            RetryOfRequestId = source.RequestId,
            TriggeredBy = triggeredBy,
            RequestedAt = requestedAt.UtcDateTime,
            LastStage = "RetryRequested",
            LastMessage = $"Retry from request {source.RequestId}.",
            LastModificationTime = DateTime.UtcNow
        });

        await PublishDbMigrationRequestedEventAsync(
            retryRecord.RequestId,
            retryRecord.TenantId,
            retryRecord.ServiceName,
            retryRecord.Mode,
            normalizedModules,
            retryRecord.TargetVersion,
            requestedAt,
            triggeredBy);

        return MapToDbMigrationRequestOutput(retryRecord);
    }

    private async Task PublishTenantRuntimeConfigChangedAsync(Guid tenantId, string reason)
    {
        await _tenantRuntimeConfigProvider.InvalidateAsync(tenantId);
        await _eventPublisher.PublishAsync(new TenantRuntimeConfigChangedEto
        {
            TenantId = tenantId,
            Reason = reason,
            ChangedAt = DateTimeOffset.UtcNow
        }, onUnitOfWorkComplete: true);
    }

    private async Task EnsureNameNotExistsAsync(string name)
    {
        if (await _tenantStore.FindByNameAsync(name) is not null)
        {
            throw new UserFriendlyException($"Tenant name already exists: {name}");
        }
    }

    private static void EnsureNameIsValid(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new UserFriendlyException("Tenant name cannot be empty.");
        }
    }

    private static void EnsureConnectionNameIsValid(string connectionName)
    {
        if (string.IsNullOrWhiteSpace(connectionName))
        {
            throw new UserFriendlyException("Connection name cannot be empty.");
        }
    }

    private static void EnsureServiceNameIsValid(string? serviceName)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return;
        }

        if (serviceName.Length > 64)
        {
            throw new UserFriendlyException("Service name length cannot exceed 64.");
        }
    }

    private static void EnsureServiceNameRequired(string? serviceName)
    {
        EnsureServiceNameIsValid(serviceName);
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            throw new UserFriendlyException("Service name cannot be empty.");
        }
    }

    private static void EnsureConnectionStringIsValid(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new UserFriendlyException("Connection string cannot be empty.");
        }
    }

    private static void EnsureDbTypeIsValid(string? dbType)
    {
        if (!string.IsNullOrWhiteSpace(dbType) && !Enum.TryParse<SqlSugar.DbType>(dbType, true, out _))
        {
            throw new UserFriendlyException($"Unsupported db type: {dbType}");
        }
    }

    private static void EnsureRuntimeOptionInputIsValid(string optionGroup, string optionKey, string optionValue)
    {
        if (string.IsNullOrWhiteSpace(optionGroup))
        {
            throw new UserFriendlyException("Runtime option group cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(optionKey))
        {
            throw new UserFriendlyException("Runtime option key cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(optionValue))
        {
            throw new UserFriendlyException("Runtime option value cannot be empty.");
        }
    }

    private static string NormalizeOptionGroup(string optionGroup)
    {
        return string.IsNullOrWhiteSpace(optionGroup) ? "General" : optionGroup.Trim();
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    private static string? NormalizeDbType(string? dbType)
    {
        if (string.IsNullOrWhiteSpace(dbType))
        {
            return null;
        }

        return Enum.TryParse<SqlSugar.DbType>(dbType, true, out var parsed)
            ? parsed.ToString()
            : dbType.Trim();
    }

    private static string? NormalizeServiceName(string? serviceName)
    {
        return string.IsNullOrWhiteSpace(serviceName)
            ? null
            : serviceName.Trim().ToLowerInvariant();
    }

    private static void EnsureMigrationModeIsValid(string mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
        {
            throw new UserFriendlyException("Migration mode cannot be empty.");
        }

        if (!string.Equals(mode, DbMigrationMode.All, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(mode, DbMigrationMode.CodeFirst, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(mode, DbMigrationMode.Script, StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException($"Unsupported migration mode: {mode}");
        }
    }

    private static string NormalizeMigrationMode(string mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
        {
            return DbMigrationMode.All;
        }

        if (string.Equals(mode, DbMigrationMode.CodeFirst, StringComparison.OrdinalIgnoreCase))
        {
            return DbMigrationMode.CodeFirst;
        }

        if (string.Equals(mode, DbMigrationMode.Script, StringComparison.OrdinalIgnoreCase))
        {
            return DbMigrationMode.Script;
        }

        return DbMigrationMode.All;
    }

    private static string? NormalizeMigrationStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        if (string.Equals(status, TenantDbMigrationSyncStatus.Pending, StringComparison.OrdinalIgnoreCase))
        {
            return TenantDbMigrationSyncStatus.Pending;
        }

        if (string.Equals(status, TenantDbMigrationSyncStatus.Running, StringComparison.OrdinalIgnoreCase))
        {
            return TenantDbMigrationSyncStatus.Running;
        }

        if (string.Equals(status, TenantDbMigrationSyncStatus.Succeeded, StringComparison.OrdinalIgnoreCase))
        {
            return TenantDbMigrationSyncStatus.Succeeded;
        }

        if (string.Equals(status, TenantDbMigrationSyncStatus.Failed, StringComparison.OrdinalIgnoreCase))
        {
            return TenantDbMigrationSyncStatus.Failed;
        }

        throw new UserFriendlyException($"Unsupported migration status: {status}");
    }

    private static string? NormalizeTargetVersion(string? targetVersion)
    {
        return string.IsNullOrWhiteSpace(targetVersion) ? null : targetVersion.Trim();
    }

    private static List<string> NormalizeModuleNames(IEnumerable<string>? moduleNames)
    {
        if (moduleNames is null)
        {
            return [];
        }

        return moduleNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? SerializeModuleNames(List<string> moduleNames)
    {
        if (moduleNames.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(moduleNames);
    }

    private static List<string> DeserializeModuleNames(string? moduleNamesJson)
    {
        if (string.IsNullOrWhiteSpace(moduleNamesJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(moduleNamesJson) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static bool CanRetry(TenantDbMigrationSyncRecord source, bool force)
    {
        if (force)
        {
            return true;
        }

        if (string.Equals(source.Status, TenantDbMigrationSyncStatus.Failed, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var now = DateTime.UtcNow;

        if (string.Equals(source.Status, TenantDbMigrationSyncStatus.Pending, StringComparison.OrdinalIgnoreCase))
        {
            return now - source.RequestedAt > PendingRetryWindow;
        }

        if (string.Equals(source.Status, TenantDbMigrationSyncStatus.Running, StringComparison.OrdinalIgnoreCase))
        {
            var startedAt = source.StartedAt ?? source.RequestedAt;
            return now - startedAt > RunningRetryWindow;
        }

        return false;
    }

    private string? GetCurrentUserName()
    {
        try
        {
            return CurrentUser?.UserName;
        }
        catch
        {
            return null;
        }
    }

    private async Task PublishDbMigrationRequestedEventAsync(
        Guid requestId,
        Guid tenantId,
        string serviceName,
        string mode,
        List<string> moduleNames,
        string? targetVersion,
        DateTimeOffset requestedAt,
        string? triggeredBy)
    {
        await _eventPublisher.PublishAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = requestId,
            TenantId = tenantId,
            ServiceName = serviceName,
            Mode = mode,
            ModuleNames = moduleNames,
            TargetVersion = targetVersion,
            RequestedAt = requestedAt,
            TriggeredBy = triggeredBy
        }, onUnitOfWorkComplete: true);
    }

    private static int NormalizeSkipCount(int skipCount, int maxResultCount)
    {
        if (skipCount <= 1)
        {
            return 0;
        }

        var pageSize = maxResultCount <= 0 ? 10 : maxResultCount;
        return (skipCount - 1) * pageSize;
    }

    private static TenantDbMigrationRequestOutputDto MapToDbMigrationRequestOutput(TenantDbMigrationSyncRecord entity)
    {
        return new TenantDbMigrationRequestOutputDto
        {
            SyncRecordId = entity.Id,
            RequestId = entity.RequestId,
            TenantId = entity.TenantId,
            ServiceName = entity.ServiceName,
            Mode = entity.Mode,
            RequestedAt = new DateTimeOffset(entity.RequestedAt, TimeSpan.Zero),
            RetryCount = entity.RetryCount,
            RetryOfRequestId = entity.RetryOfRequestId
        };
    }

    private static TenantGetOutputDto MapToOutput(TenantProfile entity)
    {
        return new TenantGetOutputDto
        {
            Id = entity.Id,
            Name = entity.Name,
            IsActive = entity.IsActive,
            Description = entity.Description,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TenantGetListOutputDto MapToListOutput(TenantProfile entity)
    {
        return new TenantGetListOutputDto
        {
            Id = entity.Id,
            Name = entity.Name,
            IsActive = entity.IsActive,
            Description = entity.Description,
            CreationTime = entity.CreationTime
        };
    }

    private static TenantConnectionConfigGetOutputDto MapToOutput(TenantConnectionConfig entity)
    {
        return new TenantConnectionConfigGetOutputDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            ServiceName = entity.ServiceName,
            ConnectionName = entity.ConnectionName,
            ConnectionString = entity.ConnectionString,
            DbType = entity.DbType,
            IsEnabled = entity.IsEnabled,
            Description = entity.Description,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TenantRuntimeOptionGetOutputDto MapToOutput(TenantRuntimeOption entity)
    {
        return new TenantRuntimeOptionGetOutputDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            OptionGroup = entity.OptionGroup,
            OptionKey = entity.OptionKey,
            OptionValue = entity.OptionValue,
            IsEnabled = entity.IsEnabled,
            Description = entity.Description,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TenantDbMigrationSyncRecordGetOutputDto MapToOutput(TenantDbMigrationSyncRecord entity)
    {
        return new TenantDbMigrationSyncRecordGetOutputDto
        {
            Id = entity.Id,
            RequestId = entity.RequestId,
            TenantId = entity.TenantId,
            ServiceName = entity.ServiceName,
            Mode = entity.Mode,
            ModuleNames = DeserializeModuleNames(entity.ModuleNamesJson),
            TargetVersion = entity.TargetVersion,
            CurrentVersion = entity.CurrentVersion,
            Status = entity.Status,
            RetryCount = entity.RetryCount,
            RetryOfRequestId = entity.RetryOfRequestId,
            TriggeredBy = entity.TriggeredBy,
            RequestedAt = entity.RequestedAt,
            StartedAt = entity.StartedAt,
            CompletedAt = entity.CompletedAt,
            LastStage = entity.LastStage,
            LastMessage = entity.LastMessage,
            LastError = entity.LastError,
            LastModificationTime = entity.LastModificationTime
        };
    }
}
