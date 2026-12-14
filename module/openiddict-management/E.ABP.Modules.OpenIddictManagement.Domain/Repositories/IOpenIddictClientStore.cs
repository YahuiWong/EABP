using E.ABP.Modules.OpenIddictManagement.Domain.Models;

namespace E.ABP.Modules.OpenIddictManagement.Domain.Repositories;

public interface IOpenIddictClientStore
{
    Task<IReadOnlyList<OpenIddictClient>> GetListAsync(string? keyword, bool? isActive);

    Task<OpenIddictClient?> FindByIdAsync(Guid id);

    Task<OpenIddictClient?> FindByClientIdAsync(string clientId);

    Task UpsertAsync(OpenIddictClient entity);

    Task DeleteAsync(Guid id);
}
