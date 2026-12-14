using E.ABP.Modules.SaasManagement.Domain.Models;

namespace E.ABP.Modules.SaasManagement.Domain.Repositories;

public interface ISaasBillingRecordStore
{
    Task AddAsync(SaasBillingRecord entity);

    Task<IReadOnlyList<SaasBillingRecord>> GetListAsync(Guid? tenantId = null);
}
