using Microsoft.Extensions.Options;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Entities.ValueObjects;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{
    public class UserDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysUserAggregateRoot> _repository;
        private RbacOptions _options;
        public UserDataSeed(ISqlSugarRepository<SysUserAggregateRoot> repository, IOptions<RbacOptions> options)
        {
            _repository = repository;
            _options = options.Value;
        }
        public async Task SeedAsync(DataSeedContext context)
        {
            if (!await _repository.IsAnyAsync(x => true))
            {
                var entities = new List<SysUserAggregateRoot>();
                SysUserAggregateRoot user1 = new SysUserAggregateRoot()
                {
                    Name = "大橙子",
                    Username = "cc",
                    Nick = "橙子",
                    EncryPassword = new EncryPasswordValueObject(_options.AdminPassword),
                    Email = "admin@example.com",
                    Phone = 13800000000,
                    Gender = GenderEnum.Male,
                    Address = "深圳",
                    Age = 20,
                    Introduction = "还有谁？",
                    OrderNum = 999,
                    Remark = "描述是什么呢？",
                    State = true
                };
                user1.BuildPassword();
                entities.Add(user1);

                SysUserAggregateRoot user2 = new SysUserAggregateRoot()
                {

                    Name = "大测试",
                    Username = "test",
                    Nick = "测试",
                    EncryPassword=new EncryPasswordValueObject("123456"),
                    Email = "admin@example.com",
                    Phone = 15900000000,
                    Gender = GenderEnum.Woman,
                    Address = "深圳",
                    Age = 18,
                    Introduction = "还有我！",
                    OrderNum = 1,
                    Remark = "我没有描述！",
                    State = true

                };
                user2.BuildPassword();
                entities.Add(user2);

                SysUserAggregateRoot user3 = new SysUserAggregateRoot()
                {

                    Name = "游客",
                    Username = "guest",
                    Nick = "测试",
                    EncryPassword = new EncryPasswordValueObject("123456"),
                    Email = "admin@example.com",
                    Phone = 15900000000,
                    Gender = GenderEnum.Woman,
                    Address = "深圳",
                    Age = 18,
                    Introduction = "临时游客",
                    OrderNum = 1,
                    Remark = "懒得创账号",
                    State = true

                };
                user3.BuildPassword();
                entities.Add(user3);


                await _repository.InsertManyAsync(entities);
            }
        }
    }
}
