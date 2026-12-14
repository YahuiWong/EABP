using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SettingManagement.SqlSugarCore.Stores;

public class SqlSugarSettingStore : ISettingStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _sqlSugarDbContext;

    public SqlSugarSettingStore(ISqlSugarDbContext sqlSugarDbContext)
    {
        _sqlSugarDbContext = sqlSugarDbContext;
    }

    public async Task<IReadOnlyList<SettingDefinition>> GetListAsync(
        string? settingKey,
        string? settingName,
        Guid? groupId,
        SettingScope scope,
        string? scopeKey,
        int skipCount,
        int maxResultCount)
    {
        var query = BuildQuery(settingKey, settingName, groupId, scope, scopeKey);
        var safeSkipCount = Math.Max(skipCount, 0);
        var safeMaxResultCount = maxResultCount <= 0 ? 10 : maxResultCount;

        var items = await query.OrderBy(x => x.SettingKey)
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToListAsync();

        return items;
    }

    public Task<int> GetCountAsync(string? settingKey, string? settingName, Guid? groupId, SettingScope scope, string? scopeKey)
    {
        var query = BuildQuery(settingKey, settingName, groupId, scope, scopeKey);
        return query.CountAsync();
    }

    public Task<int> GetCountByGroupIdAsync(Guid groupId)
    {
        return _sqlSugarDbContext.SqlSugarClient.Queryable<SettingDefinition>()
            .Where(x => x.GroupId == groupId)
            .CountAsync();
    }

    public Task<int> GetDefinitionCountByGroupIdAsync(Guid groupId)
    {
        return _sqlSugarDbContext.SqlSugarClient.Queryable<SettingDefinition>()
            .Where(x => x.GroupId == groupId)
            .Where(x => x.Scope == SettingScope.Global)
            .Where(x => x.ScopeKey == null || x.ScopeKey == string.Empty)
            .CountAsync();
    }

    public async Task<SettingDefinition?> FindByIdAsync(Guid id)
    {
        return await _sqlSugarDbContext.SqlSugarClient.Queryable<SettingDefinition>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<SettingDefinition?> FindByKeyAsync(string key, SettingScope scope, string? scopeKey)
    {
        var normalizedKey = key.Trim();
        var normalizedScopeKey = NormalizeScopeKey(scope, scopeKey);

        return await _sqlSugarDbContext.SqlSugarClient.Queryable<SettingDefinition>()
            .Where(x => x.SettingKey == normalizedKey && x.Scope == scope)
            .WhereIF(scope == SettingScope.Global, x => x.ScopeKey == null || x.ScopeKey == string.Empty)
            .WhereIF(scope != SettingScope.Global, x => x.ScopeKey == normalizedScopeKey)
            .FirstAsync();
    }

    public async Task<SettingDefinition> InsertAsync(SettingDefinition entity)
    {
        NormalizeEntity(entity);
        await _sqlSugarDbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<SettingDefinition> UpdateAsync(SettingDefinition entity)
    {
        NormalizeEntity(entity);
        await _sqlSugarDbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _sqlSugarDbContext.SqlSugarClient.Deleteable<SettingDefinition>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    public Task DeleteManyAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return Task.CompletedTask;
        }

        return _sqlSugarDbContext.SqlSugarClient.Deleteable<SettingDefinition>()
            .In(ids.ToList())
            .ExecuteCommandAsync();
    }

    public Task DeleteBySettingKeyAsync(string settingKey)
    {
        var normalizedKey = settingKey.Trim();
        return _sqlSugarDbContext.SqlSugarClient.Deleteable<SettingDefinition>()
            .Where(x => x.SettingKey == normalizedKey)
            .ExecuteCommandAsync();
    }

    private ISugarQueryable<SettingDefinition> BuildQuery(string? settingKey, string? settingName, Guid? groupId, SettingScope scope, string? scopeKey)
    {
        var normalizedScopeKey = NormalizeScopeKey(scope, scopeKey);
        var query = _sqlSugarDbContext.SqlSugarClient.Queryable<SettingDefinition>();

        if (groupId.HasValue)
        {
            var value = groupId.Value;
            query = query.Where(x => x.GroupId == value);
        }

        return query
            .Where(x => x.Scope == scope)
            .WhereIF(scope == SettingScope.Global, x => x.ScopeKey == null || x.ScopeKey == string.Empty)
            .WhereIF(scope != SettingScope.Global, x => x.ScopeKey == normalizedScopeKey)
            .WhereIF(!string.IsNullOrWhiteSpace(settingKey), x => x.SettingKey.Contains(settingKey!.Trim()))
            .WhereIF(!string.IsNullOrWhiteSpace(settingName), x => x.SettingName.Contains(settingName!.Trim()));
    }

    private static string? NormalizeScopeKey(SettingScope scope, string? scopeKey)
    {
        return scope == SettingScope.Global ? null : scopeKey?.Trim();
    }

    private static void NormalizeEntity(SettingDefinition entity)
    {
        entity.SettingName = entity.SettingName.Trim();
        entity.DisplayName = string.IsNullOrWhiteSpace(entity.DisplayName) ? null : entity.DisplayName.Trim();
        entity.SettingKey = entity.SettingKey.Trim();
        entity.SettingType = string.IsNullOrWhiteSpace(entity.SettingType) ? null : entity.SettingType.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        entity.DefaultValue = entity.DefaultValue?.Trim();
        entity.AllowedScopes = string.IsNullOrWhiteSpace(entity.AllowedScopes) ? null : entity.AllowedScopes.Trim();
        entity.ScopeKey = NormalizeScopeKey(entity.Scope, entity.ScopeKey);
    }
}
