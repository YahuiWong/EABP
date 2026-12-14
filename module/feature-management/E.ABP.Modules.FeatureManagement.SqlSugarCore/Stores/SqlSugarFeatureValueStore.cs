using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.FeatureManagement.Domain.Models;
using E.ABP.Modules.FeatureManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.FeatureManagement.SqlSugarCore.Stores;

public class SqlSugarFeatureValueStore : IFeatureValueStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarFeatureValueStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string?> GetAsync(string featureKey, Guid? tenantId)
    {
        var normalizedFeatureKey = NormalizeKey(featureKey);
        var normalizedTenantId = NormalizeTenantId(tenantId);
        var entity = await BuildTenantScopedQuery(normalizedTenantId)
            .FirstAsync(x => x.Key == normalizedFeatureKey);
        return entity?.Value;
    }

    public async Task<IDictionary<string, string>> GetAllAsync(Guid? tenantId)
    {
        var normalizedTenantId = NormalizeTenantId(tenantId);
        var items = await BuildTenantScopedQuery(normalizedTenantId)
            .ToListAsync();

        return items.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
    }

    public async Task SetAsync(string featureKey, string value, Guid? tenantId)
    {
        var normalizedFeatureKey = NormalizeKey(featureKey);
        var normalizedTenantId = NormalizeTenantId(tenantId);
        var entity = await BuildTenantScopedQuery(normalizedTenantId)
            .FirstAsync(x => x.Key == normalizedFeatureKey);

        if (entity is null)
        {
            entity = new FeatureValue
            {
                Id = Guid.NewGuid(),
                Key = normalizedFeatureKey,
                TenantId = normalizedTenantId,
                Value = value.Trim(),
                CreationTime = DateTime.UtcNow
            };
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        entity.Value = value.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public Task RemoveAsync(string featureKey, Guid? tenantId)
    {
        var normalizedFeatureKey = NormalizeKey(featureKey);
        var normalizedTenantId = NormalizeTenantId(tenantId);

        var delete = _dbContext.SqlSugarClient.Deleteable<FeatureValue>()
            .Where(x => x.Key == normalizedFeatureKey);

        if (normalizedTenantId.HasValue)
        {
            var tenant = normalizedTenantId.Value;
            return delete.Where(x => x.TenantId == tenant).ExecuteCommandAsync();
        }

        return delete.Where(x => x.TenantId == null).ExecuteCommandAsync();
    }

    public Task RemoveAllAsync(string featureKey)
    {
        var normalizedFeatureKey = NormalizeKey(featureKey);
        return _dbContext.SqlSugarClient.Deleteable<FeatureValue>()
            .Where(x => x.Key == normalizedFeatureKey)
            .ExecuteCommandAsync();
    }

    private ISugarQueryable<FeatureValue> BuildTenantScopedQuery(Guid? tenantId)
    {
        var query = _dbContext.SqlSugarClient.Queryable<FeatureValue>();
        if (tenantId.HasValue)
        {
            var tenant = tenantId.Value;
            return query.Where(x => x.TenantId == tenant);
        }

        return query.Where(x => x.TenantId == null);
    }

    private static string NormalizeKey(string key)
    {
        return key.Trim();
    }

    private static Guid? NormalizeTenantId(Guid? tenantId)
    {
        return tenantId == Guid.Empty ? null : tenantId;
    }
}
