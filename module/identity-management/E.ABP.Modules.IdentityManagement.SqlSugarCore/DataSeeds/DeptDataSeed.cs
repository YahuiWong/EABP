using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{

    public class DeptDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysDeptAggregateRoot> _repository;
        private IGuidGenerator _guidGenerator;
        public DeptDataSeed(ISqlSugarRepository<SysDeptAggregateRoot> repository, IGuidGenerator guidGenerator)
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
        public List<SysDeptAggregateRoot> GetSeedData()
        {
            var entities = new List<SysDeptAggregateRoot>();

            SysDeptAggregateRoot chengziDept = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptName = "橙子科技",
                DeptCode = "EABP",
                OrderNum = 100,
                IsDeleted = false,
                Leader = "橙子",
                Remark = "如名所指"
            };
            entities.Add(chengziDept);


            SysDeptAggregateRoot shenzhenDept = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "SZ",
                DeptName = "深圳总公司",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = chengziDept.Id
            };
            entities.Add(shenzhenDept);


            SysDeptAggregateRoot jiangxiDept = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "JX",
                DeptName = "江西总公司",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = chengziDept.Id
            };
            entities.Add(jiangxiDept);



            SysDeptAggregateRoot szDept1 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "YF",
                DeptName = "研发部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenDept.Id
            };
            entities.Add(szDept1);

            SysDeptAggregateRoot szDept2 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "SC",
                DeptName = "市场部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenDept.Id
            };
            entities.Add(szDept2);

            SysDeptAggregateRoot szDept3 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "CS",
                DeptName = "测试部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenDept.Id
            };
            entities.Add(szDept3);

            SysDeptAggregateRoot szDept4 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "CW",
                DeptName = "财务部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenDept.Id
            };
            entities.Add(szDept4);

            SysDeptAggregateRoot szDept5 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "YW",
                DeptName = "运维部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = shenzhenDept.Id
            };
            entities.Add(szDept5);


            SysDeptAggregateRoot jxDept1 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "SC",
                DeptName = "市场部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = jiangxiDept.Id
            };
            entities.Add(jxDept1);


            SysDeptAggregateRoot jxDept2 = new SysDeptAggregateRoot(_guidGenerator.Create())
            {
                DeptCode = "CW2",
                DeptName = "财务部门",
                OrderNum = 100,
                IsDeleted = false,
                ParentId = jiangxiDept.Id
            };
            entities.Add(jxDept2);


            return entities;
        }
    }
}
