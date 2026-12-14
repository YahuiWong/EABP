using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TextTemplateManagement.SqlSugarCore.Stores;

public class SqlSugarTextTemplateDefinitionStore : ITextTemplateDefinitionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTextTemplateDefinitionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TextTemplateDefinition>> GetListAsync(string? keyword)
    {
        var normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        var items = await _dbContext.SqlSugarClient.Queryable<TextTemplateDefinition>()
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedKeyword), x => x.Name.Contains(normalizedKeyword!) || x.DisplayName.Contains(normalizedKeyword!))
            .OrderBy(x => x.Name, OrderByType.Asc)
            .ToListAsync();

        return items;
    }

    public async Task<TextTemplateDefinition?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<TextTemplateDefinition>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<TextTemplateDefinition?> FindByNameAsync(string name)
    {
        var normalizedName = name.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<TextTemplateDefinition>()
            .FirstAsync(x => x.Name == normalizedName);
        return entity;
    }

    public Task UpsertAsync(TextTemplateDefinition entity)
    {
        entity.Name = entity.Name.Trim();
        entity.DisplayName = entity.DisplayName.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        entity.Layout = string.IsNullOrWhiteSpace(entity.Layout) ? null : entity.Layout.Trim();
        entity.AllowedVariablesJson = string.IsNullOrWhiteSpace(entity.AllowedVariablesJson) ? null : entity.AllowedVariablesJson.Trim();
        entity.DefaultCultureName = string.IsNullOrWhiteSpace(entity.DefaultCultureName) ? "zh-Hans" : entity.DefaultCultureName.Trim();

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<TextTemplateDefinition>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }
}
