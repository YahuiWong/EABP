using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{
    public class RoleDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysRoleAggregateRoot> _repository;
        public RoleDataSeed(ISqlSugarRepository<SysRoleAggregateRoot> repository)
        {
            _repository = repository;
        }

        public List<SysRoleAggregateRoot> GetSeedData()
        {
            var entities = new List<SysRoleAggregateRoot>();
            SysRoleAggregateRoot role1 = new SysRoleAggregateRoot()
            {

                RoleName = "管理员",
                RoleCode = "admin",
                DataScope = DataScopeEnum.ALL,
                OrderNum = 999,
                Remark = "管理员",
                IsDeleted = false
            };
            entities.Add(role1);

            SysRoleAggregateRoot role2 = new SysRoleAggregateRoot()
            {

                RoleName = "测试角色",
                RoleCode = "test",
                DataScope = DataScopeEnum.ALL,
                OrderNum = 1,
                Remark = "测试用的角色",
                IsDeleted = false
            };
            entities.Add(role2);

            SysRoleAggregateRoot role3 = new SysRoleAggregateRoot()
            {

                RoleName = "普通角色",
                RoleCode = "common",
                DataScope = DataScopeEnum.ALL,
                OrderNum = 1,
                Remark = "正常用户",
                IsDeleted = false
            };
            entities.Add(role3);

            SysRoleAggregateRoot role4 = new SysRoleAggregateRoot()
            {

                RoleName = "默认角色",
                RoleCode = "default",
                DataScope = DataScopeEnum.ALL,
                OrderNum = 1,
                Remark = "可简单浏览",
                IsDeleted = false
            };
            entities.Add(role4);


            return entities;
        }

        public async Task SeedAsync(DataSeedContext context)
        {
            if (!await _repository.IsAnyAsync(x => true))
            {
                await _repository.InsertManyAsync(GetSeedData());
            }
        }
    }
}
