using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TencentCloud.Ame.V20190916.Models;
using TencentCloud.Tiw.V20190919.Models;
using Volo.Abp.Domain.Repositories;
using Xunit;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Test.System
{
    public class UserFrameworkRbacTest : EABPrameworkRbacTestBase
    {
        private IUserService _userService;
        private ISqlSugarRepository<SysUserAggregateRoot> _repository;
        public UserFrameworkRbacTest()
        {
            _userService = ServiceProvider.GetRequiredService<IUserService>();
            _repository = ServiceProvider.GetRequiredService<ISqlSugarRepository<SysUserAggregateRoot>>();
        }

        /// <summary>
        /// 查询用户
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Get_User_Test()
        {
            var user = await _userService.GetListAsync(new UserGetListInputVo { UserName = UserConst.Admin });
            user.ShouldNotBeNull();
        }


        /// <summary>
        /// 创建用户
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Create_User_Test()
        {
            var userName = $"CreateUserTest_{Guid.NewGuid():N}".Substring(0, 28);
            await _userService.CreateAsync(new UserCreateInputVo { UserName = userName, Password = "654321" });
            var user = await _userService.GetListAsync(new UserGetListInputVo { UserName = userName });
            user.ShouldNotBeNull();
        }

        /// <summary>
        /// 更新用户
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Update_User_Test()
        {
            var userName = $"UpdateUserTest_{Guid.NewGuid():N}".Substring(0, 28);
            var createdUser = await _userService.CreateAsync(new UserCreateInputVo { Nick = "nickTest", Sex = GenderEnum.Woman, UserName = userName, Password = "654321" });
            await _userService.UpdateAsync(createdUser.Id, new UserUpdateInputVo { Nick = "nickTest2", Sex = GenderEnum.Woman, UserName = userName, Password = "123456888abc" });
            var user = await _repository._DbQueryable.Where(user => user.Username == userName).FirstAsync();
            user.ShouldNotBeNull();
            user.Nick.ShouldBe("nickTest2");
            user.Gender.ShouldBe(GenderEnum.Woman);
            user.JudgePassword("123456888abc");
        }


        /// <summary>
        /// 删除用户
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Delete_User_Test()
        {
            var userName = $"DeleteUserTest_{Guid.NewGuid():N}".Substring(0, 28);
            var createdUser = await _userService.CreateAsync(new UserCreateInputVo { UserName = userName, Password = "123456" });

            var user1 = await _repository._DbQueryable.Where(user => user.Username == userName).FirstAsync();
            user1.ShouldNotBeNull();

            await _userService.DeleteAsync(new List<Guid> { createdUser.Id });
            var user2 = await _repository._DbQueryable.Where(user => user.Username == userName).FirstAsync();
            user2.ShouldNotBeNull();
            user2.IsDeleted.ShouldBeTrue();
        }
    }
}
