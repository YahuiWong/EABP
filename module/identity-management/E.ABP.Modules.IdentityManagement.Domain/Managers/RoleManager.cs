using Volo.Abp.Domain.Services;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Domain.Managers
{
    public class RoleManager : DomainService
    {
        private ISqlSugarRepository<SysRoleAggregateRoot> _repository;
        private ISqlSugarRepository<SysRoleMenuEntity> _roleMenuRepository;
        public RoleManager(ISqlSugarRepository<SysRoleAggregateRoot> repository, ISqlSugarRepository<SysRoleMenuEntity> roleMenuRepository)
        {
            _repository = repository;
            _roleMenuRepository = roleMenuRepository;
        }

        /// <summary>
        /// 给角色设置菜单
        /// </summary>
        /// <param name="roleIds"></param>
        /// <param name="menuIds"></param>
        /// <returns></returns>
        public async Task GiveRoleSetMenuAsync(List<Guid> roleIds, List<Guid> menuIds)
        {
            //这个是需要事务的，在service中进行工作单元
            await _roleMenuRepository.DeleteAsync(u => roleIds.Contains(u.RoleId));
            //遍历用户
            foreach (var roleId in roleIds)
            {
                //添加新的关系
                List<SysRoleMenuEntity> SysRoleMenuEntity = new();
                foreach (var menu in menuIds)
                {
                    SysRoleMenuEntity.Add(new SysRoleMenuEntity() { RoleId = roleId, MenuId = menu });
                }
                //一次性批量添加
                await _roleMenuRepository.InsertRangeAsync(SysRoleMenuEntity);
            }

        }
    }
}
