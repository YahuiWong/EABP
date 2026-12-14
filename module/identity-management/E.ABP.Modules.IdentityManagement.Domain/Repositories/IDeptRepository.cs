using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Domain.Repositories;

public interface IDeptRepository : ISqlSugarRepository<SysDeptAggregateRoot, Guid>
{
    Task<List<Guid>> GetChildListAsync(Guid deptId);
    Task<List<SysDeptAggregateRoot>> GetListRoleIdAsync(Guid roleId);
}