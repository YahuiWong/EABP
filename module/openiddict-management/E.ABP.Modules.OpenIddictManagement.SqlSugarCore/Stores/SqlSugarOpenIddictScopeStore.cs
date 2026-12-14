using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.OpenIddictManagement.SqlSugarCore.Stores;

public class SqlSugarOpenIddictScopeStore : IOpenIddictScopeStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarOpenIddictScopeStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OpenIddictScope>> GetListAsync(string? keyword, bool? isEnabled)
    {
        var normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        var items = await _dbContext.SqlSugarClient.Queryable<OpenIddictScope>()
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedKeyword), x => x.Name.Contains(normalizedKeyword!) || x.DisplayName.Contains(normalizedKeyword!))
            .WhereIF(isEnabled.HasValue, x => x.IsEnabled == isEnabled!.Value)
            .OrderBy(x => x.Name, OrderByType.Asc)
            .ToListAsync();

        return items;
    }

    public async Task<OpenIddictScope?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<OpenIddictScope>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<OpenIddictScope?> FindByNameAsync(string name)
    {
        var normalizedName = name.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<OpenIddictScope>()
            .FirstAsync(x => x.Name == normalizedName);
        return entity;
    }

    public Task UpsertAsync(OpenIddictScope entity)
    {
        entity.Name = entity.Name.Trim();
        entity.DisplayName = entity.DisplayName.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        entity.ResourcesJson = string.IsNullOrWhiteSpace(entity.ResourcesJson) ? null : entity.ResourcesJson.Trim();

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<OpenIddictScope>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }
}
