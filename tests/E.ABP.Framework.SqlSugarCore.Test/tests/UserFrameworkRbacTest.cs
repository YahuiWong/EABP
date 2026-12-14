using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Test;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;


namespace E.ABP.Framework.Rbac.Test.System
{
    public class UserFrameworkRbacTest : EABPFrameworkRbacTestBase
    {
       
        private ISqlSugarRepository<SysUserAggregateRoot> _repository;
        public UserFrameworkRbacTest()
        {
            _repository = ServiceProvider.GetRequiredService<ISqlSugarRepository<SysUserAggregateRoot>>();
        }

        /// <summary>
        /// 更新用户
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Update_User_Test()
        {
            await _repository.InsertAsync(new SysUserAggregateRoot()
            {

                Name = "大测试",
                Username = "test",
                Nick = "测试",
                Email = "admin@example.com",
                Phone = 15900000000,
                Sex = SysUserAggregateRoot.GenderEnum.Woman,
                Address = "深圳",
                Age = 18,
                Introduction = "还有我！",
                OrderNum = 1,
                Remark = "我没有描述！",
                State = true

            });
            var user = await _repository.GetListAsync(user => user.Username == "test");
            user.ShouldNotBeNull();
            user.Count.ShouldBeGreaterThan(0);
            // user.Nick.ShouldBe("nickTest2");
            // user.Sex.ShouldBe(SysUserAggregateRoot.GenderEnum.Woman);
        }
    }
}
