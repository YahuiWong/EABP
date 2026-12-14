using Mapster;
using SqlSugar;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Dtos;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;

namespace E.ABP.Framework.Rbac.SqlSugarCore.Repositories
{
    public class UserRepository : SqlSugarRepository<SysUserAggregateRoot>, IUserRepository, ITransientDependency
    {
        public UserRepository(ISugarDbContextProvider<ISqlSugarDbContext> sugarDbContextProvider) : base(sugarDbContextProvider)
        {
        }
        /// <summary>
        /// 获取用户ids的全部信息
        /// </summary>
        /// <param name="userIds"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<List<SysUserAggregateRoot>> GetListUserAllInfoAsync(List<Guid> userIds)
        {
            var users = await _DbQueryable.Where(x => userIds.Contains(x.Id)).Includes(
                u =>u.Roles.Where(r => r.IsDeleted == false).ToList(), 
                r => r.Menus.Where(m => m.IsDeleted == false).ToList()
                ).ToListAsync();
            return users;
        }


        /// <summary>
        /// 获取用户id的全部信息
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<SysUserAggregateRoot> GetUserAllInfoAsync(Guid userId)
        {
            //得到用户
            var user = await _DbQueryable.Includes(
                u => u.Roles.Where(r => r.IsDeleted == false).ToList(),
                r => r.Menus.Where(m => m.IsDeleted == false).ToList()
                
                ).Includes(
                u=>u.Dept).InSingleAsync(userId);
            return user;
        }




    }
}
