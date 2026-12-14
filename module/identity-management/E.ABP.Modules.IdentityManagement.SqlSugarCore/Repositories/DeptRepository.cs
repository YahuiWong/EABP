using SqlSugar;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;

namespace E.ABP.Framework.Rbac.SqlSugarCore.Repositories
{
    public class DeptRepository : SqlSugarRepository<SysDeptAggregateRoot, Guid>, IDeptRepository, ITransientDependency
    {
        public DeptRepository(ISugarDbContextProvider<ISqlSugarDbContext> sugarDbContextProvider) : base(sugarDbContextProvider)
        {
        }

        public async Task<List<Guid>> GetChildListAsync(Guid deptId)
        {
            var entities = await _DbQueryable.ToChildListAsync(x => x.ParentId, deptId);
            return entities.Select(x => x.Id).ToList();
        }
        public async Task<List<SysDeptAggregateRoot>> GetListRoleIdAsync(Guid roleId)
        {

            return await _DbQueryable.Where(d => SqlFunc.Subqueryable<SysRoleDeptEntity>().Where(rd => rd.RoleId == roleId && d.Id == rd.DeptId).Any()).ToListAsync();
        }
    }
}
