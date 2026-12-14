using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{

    public class OrgUnitDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysOrgUnitAggregateRoot> _repository;
        private IGuidGenerator _guidGenerator;
        public OrgUnitDataSeed(ISqlSugarRepository<SysOrgUnitAggregateRoot> repository, IGuidGenerator guidGenerator)
        {
            _repository = repository;
            _guidGenerator = guidGenerator;
        }
        public async Task SeedAsync(DataSeedContext context)
        {
            if (!await _repository.IsAnyAsync(x => true))
            {
                await _repository.InsertManyAsync(GetSeedData());
            }
        }
        public List<SysOrgUnitAggregateRoot> GetSeedData()
        {
            var entities = new List<SysOrgUnitAggregateRoot>();

            SysOrgUnitAggregateRoot chengziOrgUnit = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitName = "橙子科技",
                OrgUnitCode = "EABP",
                OrderNum = 100,
                IsDeleted = false,
                Leader = "橙子",
                Remark = "如名所指"
            };
            entities.Add(chengziOrgUnit);

            SysOrgUnitAggregateRoot shenzhenOrgUnit = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "SZ",
                OrgUnitName = "深圳总公司",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = chengziOrgUnit.Id
            };
            entities.Add(shenzhenOrgUnit);

            SysOrgUnitAggregateRoot jiangxiOrgUnit = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "JX",
                OrgUnitName = "江西总公司",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = chengziOrgUnit.Id
            };
            entities.Add(jiangxiOrgUnit);

            SysOrgUnitAggregateRoot szOrgUnit1 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "YF",
                OrgUnitName = "研发部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenOrgUnit.Id
            };
            entities.Add(szOrgUnit1);

            SysOrgUnitAggregateRoot szOrgUnit2 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "SC",
                OrgUnitName = "市场部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenOrgUnit.Id
            };
            entities.Add(szOrgUnit2);

            SysOrgUnitAggregateRoot szOrgUnit3 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "CS",
                OrgUnitName = "测试部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenOrgUnit.Id
            };
            entities.Add(szOrgUnit3);

            SysOrgUnitAggregateRoot szOrgUnit4 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "CW",
                OrgUnitName = "财务部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenOrgUnit.Id
            };
            entities.Add(szOrgUnit4);

            SysOrgUnitAggregateRoot szOrgUnit5 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "YW",
                OrgUnitName = "运维部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenOrgUnit.Id
            };
            entities.Add(szOrgUnit5);

            SysOrgUnitAggregateRoot jxOrgUnit1 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "SC",
                OrgUnitName = "市场部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = jiangxiOrgUnit.Id
            };
            entities.Add(jxOrgUnit1);

            SysOrgUnitAggregateRoot jxOrgUnit2 = new SysOrgUnitAggregateRoot(_guidGenerator.Create())
            {
                OrgUnitCode = "CW2",
                OrgUnitName = "财务部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = jiangxiOrgUnit.Id
            };
            entities.Add(jxOrgUnit2);

            return entities;
        }
    }
}
