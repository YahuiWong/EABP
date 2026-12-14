using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TextTemplateManagement.SqlSugarCore.Stores;

public class SqlSugarTextTemplateContentStore : ITextTemplateContentStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTextTemplateContentStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TextTemplateContent>> GetListAsync(string? templateName)
    {
        var normalizedTemplateName = string.IsNullOrWhiteSpace(templateName) ? null : templateName.Trim();

        var items = await _dbContext.SqlSugarClient.Queryable<TextTemplateContent>()
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedTemplateName), x => x.TemplateName == normalizedTemplateName)
            .OrderBy(x => x.TemplateName, OrderByType.Asc)
            .OrderBy(x => x.CultureName, OrderByType.Asc)
            .ToListAsync();

        return items;
    }

    public async Task<TextTemplateContent?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<TextTemplateContent>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<TextTemplateContent?> FindByTemplateAndCultureAsync(string templateName, string cultureName)
    {
        var normalizedTemplateName = templateName.Trim();
        var normalizedCultureName = cultureName.Trim();

        var entity = await _dbContext.SqlSugarClient.Queryable<TextTemplateContent>()
            .FirstAsync(x => x.TemplateName == normalizedTemplateName && x.CultureName == normalizedCultureName);
        return entity;
    }

    public Task UpsertAsync(TextTemplateContent entity)
    {
        entity.TemplateName = entity.TemplateName.Trim();
        entity.CultureName = entity.CultureName.Trim();

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<TextTemplateContent>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    public Task DeleteByTemplateAsync(string templateName)
    {
        var normalizedTemplateName = templateName.Trim();
        return _dbContext.SqlSugarClient.Deleteable<TextTemplateContent>()
            .Where(x => x.TemplateName == normalizedTemplateName)
            .ExecuteCommandAsync();
    }
}
