using E.ABP.Modules.SaasManagement.Domain.Models;

namespace E.ABP.Modules.SaasManagement.Domain.Repositories;

public interface ISaasPlanStore
{
    Task UpsertAsync(SaasPlan entity);

    Task<SaasPlan?> FindByCodeAsync(string code);

    Task<IReadOnlyList<SaasPlan>> GetListAsync();

    Task DeleteAsync(string code);
}
