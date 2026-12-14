using E.ABP.Modules.OpenIddictManagement.Domain.Models;

namespace E.ABP.Modules.OpenIddictManagement.Domain.Repositories;

public interface IOpenIddictScopeStore
{
    Task<IReadOnlyList<OpenIddictScope>> GetListAsync(string? keyword, bool? isEnabled);

    Task<OpenIddictScope?> FindByIdAsync(Guid id);

    Task<OpenIddictScope?> FindByNameAsync(string name);

    Task UpsertAsync(OpenIddictScope entity);

    Task DeleteAsync(Guid id);
}
