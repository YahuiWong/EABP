using E.ABP.Modules.BpmManagement.Domain.Models;

namespace E.ABP.Modules.BpmManagement.Domain.Repositories;

public interface IBpmProcessDefinitionStore
{
    Task UpsertAsync(BpmProcessDefinition entity);

    Task<BpmProcessDefinition?> FindAsync(string key);

    Task<IReadOnlyList<BpmProcessDefinition>> GetListAsync();

    Task DeleteAsync(string key);
}
