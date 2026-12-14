using SqlSugar;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;

namespace E.ABP.Framework.Rbac.SqlSugarCore.Repositories
{
    public class OrganizationUnitRepository : SqlSugarRepository<SysOrgUnitAggregateRoot, Guid>, IOrganizationUnitRepository, ITransientDependency
    {
        public OrganizationUnitRepository(ISugarDbContextProvider<ISqlSugarDbContext> sugarDbContextProvider) : base(sugarDbContextProvider)
        {
        }

        public async Task<List<Guid>> GetChildListAsync(Guid orgUnitId)
        {
            var entities = await _DbQueryable.ToChildListAsync(x => x.ParentId, orgUnitId);
            return entities.Select(x => x.Id).ToList();
        }
    }
}
