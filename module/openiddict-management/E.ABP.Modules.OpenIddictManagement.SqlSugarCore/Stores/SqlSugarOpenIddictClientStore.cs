using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.OpenIddictManagement.SqlSugarCore.Stores;

public class SqlSugarOpenIddictClientStore : IOpenIddictClientStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarOpenIddictClientStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OpenIddictClient>> GetListAsync(string? keyword, bool? isActive)
    {
        var normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        var items = await _dbContext.SqlSugarClient.Queryable<OpenIddictClient>()
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedKeyword), x => x.ClientId.Contains(normalizedKeyword!) || x.ClientName.Contains(normalizedKeyword!))
            .WhereIF(isActive.HasValue, x => x.IsActive == isActive!.Value)
            .OrderBy(x => x.ClientId, OrderByType.Asc)
            .ToListAsync();

        return items;
    }

    public async Task<OpenIddictClient?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<OpenIddictClient>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<OpenIddictClient?> FindByClientIdAsync(string clientId)
    {
        var normalizedClientId = clientId.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<OpenIddictClient>()
            .FirstAsync(x => x.ClientId == normalizedClientId);
        return entity;
    }

    public Task UpsertAsync(OpenIddictClient entity)
    {
        entity.ClientId = entity.ClientId.Trim();
        entity.ClientName = entity.ClientName.Trim();
        entity.ClientSecret = string.IsNullOrWhiteSpace(entity.ClientSecret) ? null : entity.ClientSecret.Trim();
        entity.RedirectUrisJson = string.IsNullOrWhiteSpace(entity.RedirectUrisJson) ? null : entity.RedirectUrisJson.Trim();
        entity.PostLogoutRedirectUrisJson = string.IsNullOrWhiteSpace(entity.PostLogoutRedirectUrisJson) ? null : entity.PostLogoutRedirectUrisJson.Trim();
        entity.PermissionsJson = string.IsNullOrWhiteSpace(entity.PermissionsJson) ? null : entity.PermissionsJson.Trim();
        entity.AllowedScopesJson = string.IsNullOrWhiteSpace(entity.AllowedScopesJson) ? null : entity.AllowedScopesJson.Trim();
        entity.AccessTokenLifetimeSeconds = entity.AccessTokenLifetimeSeconds <= 0 ? 3600 : entity.AccessTokenLifetimeSeconds;
        entity.RefreshTokenLifetimeSeconds = entity.RefreshTokenLifetimeSeconds <= 0 ? 2592000 : entity.RefreshTokenLifetimeSeconds;

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<OpenIddictClient>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }
}
