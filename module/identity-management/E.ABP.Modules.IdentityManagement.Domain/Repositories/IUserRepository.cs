using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Domain.Repositories;

public interface IUserRepository : ISqlSugarRepository<SysUserAggregateRoot>
{
    /// <summary>
    /// 获取用户的所有信息
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    Task<SysUserAggregateRoot> GetUserAllInfoAsync(Guid userId);
    /// <summary>
    /// 批量获取用户的所有信息
    /// </summary>
    /// <param name="userIds"></param>
    /// <returns></returns>
    Task<List<SysUserAggregateRoot>> GetListUserAllInfoAsync(List<Guid> userIds);

}