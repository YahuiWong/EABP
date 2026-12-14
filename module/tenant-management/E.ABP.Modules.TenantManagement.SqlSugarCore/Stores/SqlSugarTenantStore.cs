using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;

public class SqlSugarTenantStore : ITenantStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TenantProfile>> GetListAsync(string? name, bool? isActive, int skipCount, int maxResultCount)
    {
        var safeSkipCount = Math.Max(skipCount, 0);
        var safeMaxResultCount = maxResultCount <= 0 ? 10 : maxResultCount;
        var query = BuildQuery(name, isActive);

        var items = await query
            .OrderBy(x => x.CreationTime, SqlSugar.OrderByType.Desc)
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToListAsync();

        return items;
    }

    public Task<int> GetCountAsync(string? name, bool? isActive)
    {
        return BuildQuery(name, isActive).CountAsync();
    }

    public async Task<TenantProfile?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantProfile>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<TenantProfile?> FindByNameAsync(string name)
    {
        var normalizedName = NormalizeName(name);
        return await _dbContext.SqlSugarClient.Queryable<TenantProfile>()
            .FirstAsync(x => x.Name == normalizedName);
    }

    public async Task<TenantProfile> InsertAsync(TenantProfile entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<TenantProfile> UpdateAsync(TenantProfile entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<TenantProfile>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private SqlSugar.ISugarQueryable<TenantProfile> BuildQuery(string? name, bool? isActive)
    {
        return _dbContext.SqlSugarClient.Queryable<TenantProfile>()
            .WhereIF(!string.IsNullOrWhiteSpace(name), x => x.Name.Contains(name!.Trim()))
            .WhereIF(isActive.HasValue, x => x.IsActive == isActive!.Value);
    }

    private static string NormalizeName(string name)
    {
        return name.Trim();
    }

    private static void NormalizeEntity(TenantProfile entity)
    {
        entity.Name = NormalizeName(entity.Name);
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
    }
}
