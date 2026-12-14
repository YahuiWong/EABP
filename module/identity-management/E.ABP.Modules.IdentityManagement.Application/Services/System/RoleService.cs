using Mapster;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Managers;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Framework.Rbac.Application.Services.System
{
    /// <summary>
    /// Role服务实现
    /// </summary>
    public class RoleService : EABPCrudAppService<SysRoleAggregateRoot, RoleGetOutputDto, RoleGetListOutputDto, Guid,
            RoleGetListInputVo, RoleCreateInputVo, RoleUpdateInputVo>,
        IRoleService
    {
        public RoleService(RoleManager roleManager, ISqlSugarRepository<SysRoleDeptEntity> roleDeptRepository,
            ISqlSugarRepository<SysUserRoleEntity> userRoleRepository,
            ISqlSugarRepository<SysRoleAggregateRoot, Guid> repository, ISqlSugarRepository<SysRoleMenuEntity> sysMenuRepository, IObjectMapper mapper) : base(repository)
        {
            _sysMenuRepository = sysMenuRepository;
            _mapper = mapper;
            (_roleManager, _roleDeptRepository, _userRoleRepository, _repository) =
                (roleManager, roleDeptRepository, userRoleRepository, repository);
        }

        private ISqlSugarRepository<SysRoleAggregateRoot, Guid> _repository;
        private RoleManager _roleManager { get; set; }

        private ISqlSugarRepository<SysRoleDeptEntity> _roleDeptRepository;

        private ISqlSugarRepository<SysUserRoleEntity> _userRoleRepository;
        private readonly ISqlSugarRepository<SysRoleMenuEntity> _sysMenuRepository;
        private readonly IObjectMapper _mapper;
        
        private async Task UpdateRoleMenusInternalAsync(Guid roleId, List<Guid>? menuIds)
        {
            await _sysMenuRepository.DeleteAsync(w => w.RoleId == roleId);

            var uniqueMenuIds = (menuIds ?? new List<Guid>()).Distinct().ToList();
            if (uniqueMenuIds.Count == 0)
            {
                return;
            }

            var sysRoleMenus = uniqueMenuIds.Select(s => new SysRoleMenuEntity
            {
                MenuId = s,
                RoleId = roleId,
            }).ToList();

            await _sysMenuRepository.InsertRangeAsync(sysRoleMenus);
        }

        private async Task UpdateRoleDataScopeInternalAsync(Guid roleId, DataScopeEnum dataScope, List<Guid>? deptIds, bool replaceCustomDeptWhenNull)
        {
            if (dataScope != DataScopeEnum.CUSTOM)
            {
                await _roleDeptRepository.DeleteAsync(x => x.RoleId == roleId);
                return;
            }

            if (deptIds is null && !replaceCustomDeptWhenNull)
            {
                return;
            }

            var uniqueDeptIds = (deptIds ?? new List<Guid>()).Distinct().ToList();

            await _roleDeptRepository.DeleteAsync(x => x.RoleId == roleId);

            if (uniqueDeptIds.Count == 0)
            {
                return;
            }

            var insertEntities = uniqueDeptIds.Select(x => new SysRoleDeptEntity
            {
                DeptId = x,
                RoleId = roleId
            }).ToList();

            await _roleDeptRepository.InsertRangeAsync(insertEntities);
        }

        [Permission("system:role:edit")]
        [Route("role/data-scope")]
        [UnitOfWork]
        public async Task UpdateDataScopeAsync(UpdateDataScopeInput input)
        {
            var entity = await _repository.GetByIdAsync(input.RoleId);
            entity.DataScope = input.DataScope;

            await _repository.UpdateAsync(entity);
            await UpdateRoleDataScopeInternalAsync(input.RoleId, input.DataScope, input.DeptIds, replaceCustomDeptWhenNull: true);
        }

        [Permission("system:role:list")]
        public override async Task<PagedResultDto<RoleGetListOutputDto>> GetListAsync(RoleGetListInputVo input)
        {
            RefAsync<int> total = 0;

            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(!string.IsNullOrEmpty(input.RoleCode), x => x.RoleCode.Contains(input.RoleCode!))
                .WhereIF(!string.IsNullOrEmpty(input.RoleName), x => x.RoleName.Contains(input.RoleName!))
                .WhereIF(input.State is not null, x => x.State == input.State)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<RoleGetListOutputDto>(total, await MapToGetListOutputDtosAsync(entities));
        }

        /// <summary>
        /// 添加角色
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [Permission("system:role:add")]
        [UnitOfWork]
        public override async Task<RoleGetOutputDto> CreateAsync(RoleCreateInputVo input)
        {
            var isExist =
                await _repository.IsAnyAsync(x => x.RoleCode == input.RoleCode || x.RoleName == input.RoleName);
            if (isExist)
            {
                throw new UserFriendlyException(RoleConst.Exist);
            }

            var entity = await MapToEntityAsync(input);
            await _repository.InsertAsync(entity);
            await UpdateRoleMenusInternalAsync(entity.Id, input.MenuIds);
            await UpdateRoleDataScopeInternalAsync(entity.Id, entity.DataScope, input.DeptIds, replaceCustomDeptWhenNull: true);

            return await GetAsync(entity.Id);
        }

        /// <summary>
        /// 修改角色
        /// </summary>
        /// <param name="id"></param>
        /// <param name="input"></param>
        /// <returns></returns>
        [Permission("system:role:edit")]
        [UnitOfWork]
        public override async Task<RoleGetOutputDto> UpdateAsync(Guid id, RoleUpdateInputVo input)
        {
            var entity = await _repository.GetByIdAsync(id);
            var originalDataScope = entity.DataScope;

            var isExist = await _repository._DbQueryable.Where(x => x.Id != entity.Id).AnyAsync(x => x.RoleCode == input.RoleCode || x.RoleName == input.RoleName);
            if (isExist)
            {
                throw new UserFriendlyException(RoleConst.Exist);
            }

            await MapToEntityAsync(input, entity);
            await _repository.UpdateAsync(entity);

            if (input.MenuIds is not null)
            {
                await UpdateRoleMenusInternalAsync(id, input.MenuIds);
            }

            var shouldReplaceCustomDeptWhenNull = input.DeptIds is not null || originalDataScope != input.DataScope;
            await UpdateRoleDataScopeInternalAsync(id, input.DataScope, input.DeptIds, shouldReplaceCustomDeptWhenNull);

            return await GetAsync(id);
        }


        /// <summary>
        /// 更新状态
        /// </summary>
        /// <param name="id"></param>
        /// <param name="state"></param>
        /// <returns></returns>
        [Route("role/{id}/{state}")]
        [Permission("system:role:edit")]
        public async Task<RoleGetOutputDto> UpdateStateAsync([FromRoute] Guid id, [FromRoute] bool state)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null)
            {
                throw new ApplicationException("角色未存在");
            }

            entity.State = state;
            await _repository.UpdateAsync(entity);
            return await MapToGetOutputDtoAsync(entity);
        }

        [Permission("system:role:query")]
        public override async Task<RoleGetOutputDto> GetAsync(Guid id)
        {
            var dto = await base.GetAsync(id);
            dto.MenuIds = await GetMenuidsAsync(id);
            dto.DeptIds = await GetDeptIdsAsync(id);
            return dto;
        }

        [Permission("system:role:remove")]
        [UnitOfWork]
        public override async Task<bool> DeleteAsync(IEnumerable<Guid> ids)
        {
            var roleIds = ids.Distinct().ToList();
            if (roleIds.Count == 0)
            {
                return true;
            }

            await _sysMenuRepository.DeleteAsync(x => roleIds.Contains(x.RoleId));
            await _roleDeptRepository.DeleteAsync(x => roleIds.Contains(x.RoleId));
            await _userRoleRepository.DeleteAsync(x => roleIds.Contains(x.RoleId));
            return await base.DeleteAsync(roleIds);
        }


        /// <summary>
        /// 获取角色下的用户
        /// </summary>
        /// <param name="roleId"></param>
        /// <param name="input"></param>
        /// <param name="isAllocated">是否在该角色下</param>
        /// <returns></returns>
        [Route("role/auth-user/{roleId}/{isAllocated}")]
        [Permission("system:role:query")]
        public async Task<PagedResultDto<UserGetListOutputDto>> GetAuthUserByRoleIdAsync([FromRoute] Guid roleId,
            [FromRoute] bool isAllocated, [FromQuery] RoleAuthUserGetListInput input)
        {
            PagedResultDto<UserGetListOutputDto> output;
            //角色下已授权用户
            if (isAllocated == true)
            {
                output = await GetAllocatedAuthUserByRoleIdAsync(roleId, input);
            }
            //角色下未授权用户
            else
            {
                output = await GetNotAllocatedAuthUserByRoleIdAsync(roleId, input);
            }

            return output;
        }

        private async Task<PagedResultDto<UserGetListOutputDto>> GetAllocatedAuthUserByRoleIdAsync(Guid roleId,
            RoleAuthUserGetListInput input)
        {
            RefAsync<int> total = 0;
            var output = await _userRoleRepository._DbQueryable
                .LeftJoin<SysUserAggregateRoot>((ur, u) => ur.UserId == u.Id && ur.RoleId == roleId)
                .Where((ur, u) => ur.RoleId == roleId)
                .WhereIF(!string.IsNullOrEmpty(input.UserName), (ur, u) => u.Username.Contains(input.UserName))
                .WhereIF(input.Phone is not null, (ur, u) => u.Phone.ToString().Contains(input.Phone.ToString()))
                .Select((ur, u) => new UserGetListOutputDto { Id = u.Id }, true)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<UserGetListOutputDto>(total, output);
        }

        private async Task<PagedResultDto<UserGetListOutputDto>> GetNotAllocatedAuthUserByRoleIdAsync(Guid roleId,
            RoleAuthUserGetListInput input)
        {
            RefAsync<int> total = 0;
            var entities = await _userRoleRepository._Db.Queryable<SysUserAggregateRoot>()
                .Where(u => SqlFunc.Subqueryable<SysUserRoleEntity>().Where(x => x.RoleId == roleId)
                    .Where(x => x.UserId == u.Id).NotAny())
                .WhereIF(!string.IsNullOrEmpty(input.UserName), u => u.Username.Contains(input.UserName))
                .WhereIF(input.Phone is not null, u => u.Phone.ToString().Contains(input.Phone.ToString()))
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            var output = entities.Adapt<List<UserGetListOutputDto>>();
            return new PagedResultDto<UserGetListOutputDto>(total, output);
        }


        /// <summary>
        /// 批量给用户授权
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [Permission("system:role:edit")]
        public async Task CreateAuthUserAsync([FromBody] RoleAuthUserCreateOrDeleteInput input)
        {
            var userRoleEntities = input.UserIds.Select(u => new SysUserRoleEntity { RoleId = input.RoleId, UserId = u })
                .ToList();
            await _userRoleRepository.InsertRangeAsync(userRoleEntities);
        }


        /// <summary>
        /// 批量取消授权
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [Permission("system:role:edit")]
        public async Task DeleteAuthUserAsync([FromBody] RoleAuthUserCreateOrDeleteInput input)
        {
            await _userRoleRepository._Db.Deleteable<SysUserRoleEntity>().Where(x => x.RoleId == input.RoleId)
                .Where(x => input.UserIds.Contains(x.UserId))
                .ExecuteCommandAsync();
            ;
        }
        
        [Permission("system:role:query")]
        public async Task<List<Guid>> GetMenuidsAsync(Guid roleId)
        {
            var ids = await _sysMenuRepository._DbQueryable.Where(rm => rm.RoleId == roleId).Select(m=>m.MenuId).ToListAsync();
            return ids;
        }

        private async Task<List<Guid>> GetDeptIdsAsync(Guid roleId)
        {
            return await _roleDeptRepository._DbQueryable
                .Where(rd => rd.RoleId == roleId)
                .Select(rd => rd.DeptId)
                .ToListAsync();
        }

        [Route("role/menus/{roleid}")]
        [Permission("system:role:edit")]
        [UnitOfWork]
        public async Task<bool> UpdateMenus([FromRoute]Guid roleid,[FromBody]List<Guid> menuids)
        {
            await UpdateRoleMenusInternalAsync(roleid, menuids);
            return true;
        }
        
        [Permission("system:role:list")]
        public async Task<List<OptionResponse<Guid>>> GetOptionsAsync()
        {
            List<OptionResponse<Guid>> dataResult = new List<OptionResponse<Guid>>();
            var entities = await _repository._DbQueryable
                .Where(x=>x.State==true)
                // .Where(x=>x.DictType== dicType)
                .OrderByDescending(x => x.OrderNum)
                .ToListAsync();
            // var list = await  _sysMenuRepository.AsQueryable()
            //         .OrderBy(o=>o.Id, OrderByType.Desc)
            //         .ToListAsync()
            //     ;
            var rootIds = entities.ToList();
            dataResult.AddRange(_mapper.Map<List<SysRoleAggregateRoot>,List<OptionResponse<Guid>>>(rootIds));
            
            return dataResult;
        }
      
    }
}
