using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;

public class SqlSugarTenantDbMigrationSyncRecordStore : ITenantDbMigrationSyncRecordStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantDbMigrationSyncRecordStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> GetCountAsync(Guid? tenantId, string? serviceName, string? status)
    {
        return BuildQuery(tenantId, serviceName, status).CountAsync();
    }

    public async Task<IReadOnlyList<TenantDbMigrationSyncRecord>> GetListAsync(
        Guid? tenantId,
        string? serviceName,
        string? status,
        int skipCount,
        int maxResultCount)
    {
        var safeSkipCount = Math.Max(skipCount, 0);
        var safeMaxResultCount = maxResultCount <= 0 ? 10 : maxResultCount;

        return await BuildQuery(tenantId, serviceName, status)
            .OrderBy(x => x.RequestedAt, OrderByType.Desc)
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToListAsync();
    }

    public async Task<TenantDbMigrationSyncRecord?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantDbMigrationSyncRecord>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<TenantDbMigrationSyncRecord?> FindByRequestAndServiceAsync(Guid requestId, string serviceName)
    {
        var normalizedServiceName = NormalizeServiceName(serviceName);
        return await _dbContext.SqlSugarClient.Queryable<TenantDbMigrationSyncRecord>()
            .FirstAsync(x => x.RequestId == requestId && x.ServiceName == normalizedServiceName);
    }

    public async Task<TenantDbMigrationSyncRecord> InsertAsync(TenantDbMigrationSyncRecord entity)
    {
        Normalize(entity);
        var existing = await FindByRequestAndServiceAsync(entity.RequestId, entity.ServiceName);
        if (existing is not null)
        {
            return existing;
        }

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<TenantDbMigrationSyncRecord> UpdateAsync(TenantDbMigrationSyncRecord entity)
    {
        Normalize(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    private ISugarQueryable<TenantDbMigrationSyncRecord> BuildQuery(Guid? tenantId, string? serviceName, string? status)
    {
        var normalizedServiceName = NormalizeServiceName(serviceName);
        var normalizedStatus = NormalizeStatus(status);

        return _dbContext.SqlSugarClient.Queryable<TenantDbMigrationSyncRecord>()
            .WhereIF(tenantId.HasValue, x => x.TenantId == tenantId!.Value)
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedServiceName), x => x.ServiceName == normalizedServiceName)
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedStatus), x => x.Status == normalizedStatus);
    }

    private static void Normalize(TenantDbMigrationSyncRecord entity)
    {
        entity.ServiceName = NormalizeServiceName(entity.ServiceName) ?? string.Empty;
        entity.Mode = string.IsNullOrWhiteSpace(entity.Mode) ? "All" : entity.Mode.Trim();
        entity.Status = NormalizeStatus(entity.Status) ?? "Pending";
        entity.ModuleNamesJson = string.IsNullOrWhiteSpace(entity.ModuleNamesJson)
            ? null
            : entity.ModuleNamesJson.Trim();
        entity.TargetVersion = string.IsNullOrWhiteSpace(entity.TargetVersion)
            ? null
            : entity.TargetVersion.Trim();
        entity.CurrentVersion = string.IsNullOrWhiteSpace(entity.CurrentVersion)
            ? null
            : entity.CurrentVersion.Trim();
        entity.TriggeredBy = string.IsNullOrWhiteSpace(entity.TriggeredBy)
            ? null
            : entity.TriggeredBy.Trim();
        entity.LastStage = string.IsNullOrWhiteSpace(entity.LastStage)
            ? null
            : entity.LastStage.Trim();
        entity.LastMessage = string.IsNullOrWhiteSpace(entity.LastMessage)
            ? null
            : entity.LastMessage.Trim();
        entity.LastError = string.IsNullOrWhiteSpace(entity.LastError)
            ? null
            : entity.LastError.Trim();
    }

    private static string? NormalizeServiceName(string? serviceName)
    {
        return string.IsNullOrWhiteSpace(serviceName)
            ? null
            : serviceName.Trim().ToLowerInvariant();
    }

    private static string? NormalizeStatus(string? status)
    {
        return string.IsNullOrWhiteSpace(status)
            ? null
            : status.Trim();
    }
}
