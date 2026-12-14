using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.LanguageManagement.Domain.Models;
using E.ABP.Modules.LanguageManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.LanguageManagement.SqlSugarCore.Stores;

public class SqlSugarLanguageTextStore : ILanguageTextStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarLanguageTextStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(LanguageTextEntry entry)
    {
        Normalize(entry);
        var existing = await _dbContext.SqlSugarClient.Queryable<LanguageTextEntry>()
            .FirstAsync(x => x.Resource == entry.Resource && x.Culture == entry.Culture && x.Key == entry.Key);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entry).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entry).ExecuteCommandAsync();
    }

    public async Task<LanguageTextEntry?> FindAsync(string resource, string culture, string key)
    {
        return await _dbContext.SqlSugarClient.Queryable<LanguageTextEntry>()
            .FirstAsync(x =>
                x.Resource == resource.Trim() &&
                x.Culture == culture.Trim() &&
                x.Key == key.Trim());
    }

    public async Task<IReadOnlyList<LanguageTextEntry>> GetListAsync(string resource, string culture)
    {
        return await _dbContext.SqlSugarClient.Queryable<LanguageTextEntry>()
            .Where(x => x.Resource == resource.Trim() && x.Culture == culture.Trim())
            .OrderBy(x => x.Key, OrderByType.Asc)
            .ToListAsync();
    }

    public Task DeleteAsync(string resource, string culture, string key)
    {
        return _dbContext.SqlSugarClient.Deleteable<LanguageTextEntry>()
            .Where(x =>
                x.Resource == resource.Trim() &&
                x.Culture == culture.Trim() &&
                x.Key == key.Trim())
            .ExecuteCommandAsync();
    }

    private static void Normalize(LanguageTextEntry entry)
    {
        entry.Resource = string.IsNullOrWhiteSpace(entry.Resource) ? "Default" : entry.Resource.Trim();
        entry.Culture = string.IsNullOrWhiteSpace(entry.Culture) ? "en" : entry.Culture.Trim();
        entry.Key = entry.Key.Trim();
        entry.Value = entry.Value.Trim();
        entry.LastModificationTime = DateTime.UtcNow;
    }
}
