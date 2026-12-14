using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Domain.Repositories;

public interface IOrganizationUnitRepository : ISqlSugarRepository<SysOrgUnitAggregateRoot, Guid>
{
    Task<List<Guid>> GetChildListAsync(Guid orgUnitId);
}
