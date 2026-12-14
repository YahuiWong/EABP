using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.ReportManagement.Domain.Models;
using E.ABP.Modules.ReportManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.ReportManagement.SqlSugarCore.Stores;

public class SqlSugarReportDefinitionStore : IReportDefinitionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarReportDefinitionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(ReportDefinition entity)
    {
        Normalize(entity);
        var existing = await _dbContext.SqlSugarClient.Queryable<ReportDefinition>()
            .FirstAsync(x => x.Key == entity.Key);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<ReportDefinition?> FindAsync(string key)
    {
        return await _dbContext.SqlSugarClient.Queryable<ReportDefinition>()
            .FirstAsync(x => x.Key == key.Trim());
    }

    public async Task<IReadOnlyList<ReportDefinition>> GetListAsync()
    {
        return await _dbContext.SqlSugarClient.Queryable<ReportDefinition>()
            .OrderBy(x => x.Key, OrderByType.Asc)
            .ToListAsync();
    }

    public Task DeleteAsync(string key)
    {
        return _dbContext.SqlSugarClient.Deleteable<ReportDefinition>()
            .Where(x => x.Key == key.Trim())
            .ExecuteCommandAsync();
    }

    private static void Normalize(ReportDefinition entity)
    {
        entity.Key = entity.Key.Trim();
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? string.Empty : entity.Description.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
    }
}
