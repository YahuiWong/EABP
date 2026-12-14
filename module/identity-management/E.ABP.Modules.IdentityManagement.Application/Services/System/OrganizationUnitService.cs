using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Services.System;

/// <summary>
/// Organization Unit 服务实现。
/// 对外暴露独立的 organization-unit contract，内部使用独立的 sys_org_unit 存储。
/// </summary>
public class OrganizationUnitService
    : EABPCrudAppService<
        SysOrgUnitAggregateRoot,
        OrganizationUnitGetOutputDto,
        OrganizationUnitGetListOutputDto,
        Guid,
        OrganizationUnitGetListInput,
        OrganizationUnitCreateInput,
        OrganizationUnitUpdateInput>,
      IOrganizationUnitService
{
    private readonly IOrganizationUnitRepository _orgUnitRepository;
    private readonly IUserRepository _userRepository;
    private readonly ISqlSugarRepository<SysRoleAggregateRoot, Guid> _roleRepository;
    private readonly ISqlSugarRepository<SysRoleDeptEntity> _roleDeptRepository;

    public OrganizationUnitService(
        IOrganizationUnitRepository repository,
        IUserRepository userRepository,
        ISqlSugarRepository<SysRoleAggregateRoot, Guid> roleRepository,
        ISqlSugarRepository<SysRoleDeptEntity> roleDeptRepository)
        : base(repository)
    {
        _orgUnitRepository = repository;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _roleDeptRepository = roleDeptRepository;
    }

    public override async Task<OrganizationUnitGetOutputDto> CreateAsync(OrganizationUnitCreateInput input)
    {
        await CheckCreatePolicyAsync();
        await CheckCreateInputDtoAsync(input);

        var entity = new SysOrgUnitAggregateRoot
        {
            State = input.State,
            OrgUnitName = input.OrganizationUnitName.Trim(),
            OrgUnitCode = input.OrganizationUnitCode.Trim(),
            Leader = input.Leader,
            ParentId = NormalizeParentId(input.ParentId),
            Remark = input.Remark,
            OrderNum = input.OrderNum
        };

        await Repository.InsertAsync(entity, autoSave: true);
        return MapToOrganizationUnitGetOutputDto(entity);
    }

    public override async Task<OrganizationUnitGetOutputDto> UpdateAsync(Guid id, OrganizationUnitUpdateInput input)
    {
        await CheckUpdatePolicyAsync();

        var entity = await _orgUnitRepository.GetByIdAsync(id);
        await CheckUpdateInputDtoAsync(entity, input);

        entity.State = input.State;
        entity.OrgUnitName = input.OrganizationUnitName.Trim();
        entity.OrgUnitCode = input.OrganizationUnitCode.Trim();
        entity.Leader = input.Leader;
        entity.ParentId = NormalizeParentId(input.ParentId);
        entity.Remark = input.Remark;
        entity.OrderNum = input.OrderNum;

        await Repository.UpdateAsync(entity, autoSave: true);
        return MapToOrganizationUnitGetOutputDto(entity);
    }

    public override async Task<OrganizationUnitGetOutputDto> GetAsync(Guid id)
    {
        var entity = await _orgUnitRepository.GetByIdAsync(id);
        return MapToOrganizationUnitGetOutputDto(entity);
    }

    public override async Task<PagedResultDto<OrganizationUnitGetListOutputDto>> GetListAsync(OrganizationUnitGetListInput input)
    {
        RefAsync<int> total = 0;
        var entities = await _orgUnitRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .WhereIF(!string.IsNullOrWhiteSpace(input.OrganizationUnitName), x => x.OrgUnitName.Contains(input.OrganizationUnitName!))
            .WhereIF(!string.IsNullOrWhiteSpace(input.OrganizationUnitCode), x => x.OrgUnitCode.Contains(input.OrganizationUnitCode!))
            .WhereIF(input.State is not null, x => x.State == input.State)
            .OrderBy(x => x.OrderNum, OrderByType.Asc)
            .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

        return new PagedResultDto<OrganizationUnitGetListOutputDto>(
            total,
            entities.Select(MapToOrganizationUnitGetListOutputDto).ToList());
    }

    public async Task<List<OrganizationUnitGetItemOutputDto>> GetAllListAsync(OrganizationUnitGetListInput input)
    {
        var entities = await _orgUnitRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .WhereIF(!string.IsNullOrWhiteSpace(input.OrganizationUnitName), x => x.OrgUnitName.Contains(input.OrganizationUnitName!))
            .WhereIF(!string.IsNullOrWhiteSpace(input.OrganizationUnitCode), x => x.OrgUnitCode.Contains(input.OrganizationUnitCode!))
            .WhereIF(input.State is not null, x => x.State == input.State)
            .OrderBy(x => x.OrderNum)
            .ToTreeAsync(x => x.Children, x => x.ParentId, Guid.Empty);

        return entities.Select(MapToOrganizationUnitGetItemOutputDto).ToList();
    }

    public async Task<List<OptionResponse<Guid>>> GetOptionsAsync()
    {
        var entities = await _orgUnitRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.OrderNum)
            .ToTreeAsync(x => x.Children, x => x.ParentId, Guid.Empty);

        return entities.Select(MapToOrganizationUnitOption).ToList();
    }

    [HttpGet]
    [Route("organization-unit/{orgUnitId}/members")]
    public async Task<PagedResultDto<OrganizationUnitMemberGetListOutputDto>> GetMemberListAsync(
        Guid orgUnitId,
        OrganizationUnitMemberGetListInput input)
    {
        RefAsync<int> total = 0;
        var items = await _userRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => x.DeptId == orgUnitId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                x => x.Username.Contains(input.Keyword!) ||
                     x.Name.Contains(input.Keyword!) ||
                     x.Nick.Contains(input.Keyword!))
            .LeftJoin<SysDeptAggregateRoot>((user, dept) => user.DeptId == dept.Id)
            .OrderByDescending(user => user.CreationTime)
            .Select((user, dept) => new OrganizationUnitMemberGetListOutputDto
            {
                Id = user.Id,
                UserName = user.Username,
                Name = user.Name,
                Nick = user.Nick,
                Phone = user.Phone,
                State = user.State,
                OrganizationUnitId = user.DeptId,
                OrganizationUnitName = dept.DeptName,
                CreationTime = user.CreationTime
            })
            .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

        return new PagedResultDto<OrganizationUnitMemberGetListOutputDto>(total, items);
    }

    [HttpPost]
    [Route("organization-unit/{orgUnitId}/members:assign")]
    public async Task AssignMembersAsync(Guid orgUnitId, OrganizationUnitMemberAssignInput input)
    {
        await UpdateMemberDeptAsync(orgUnitId, input.UserIds, clearDept: false);
    }

    [HttpPost]
    [Route("organization-unit/{orgUnitId}/members:remove")]
    public async Task RemoveMembersAsync(Guid orgUnitId, OrganizationUnitMemberAssignInput input)
    {
        await UpdateMemberDeptAsync(orgUnitId, input.UserIds, clearDept: true);
    }

    [HttpGet]
    [Route("organization-unit/{orgUnitId}/roles")]
    public async Task<PagedResultDto<OrganizationUnitRoleGetListOutputDto>> GetRoleListAsync(
        Guid orgUnitId,
        OrganizationUnitRoleGetListInput input)
    {
        RefAsync<int> total = 0;
        var items = await _roleRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => SqlFunc.Subqueryable<SysRoleDeptEntity>().Where(rd => rd.RoleId == x.Id && rd.DeptId == orgUnitId).Any())
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                x => x.RoleName.Contains(input.Keyword!) || x.RoleCode.Contains(input.Keyword!))
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new OrganizationUnitRoleGetListOutputDto
            {
                Id = x.Id,
                RoleName = x.RoleName,
                RoleCode = x.RoleCode,
                DataScope = (int)x.DataScope,
                State = x.State,
                OrderNum = x.OrderNum,
                CreationTime = x.CreationTime
            })
            .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

        return new PagedResultDto<OrganizationUnitRoleGetListOutputDto>(total, items);
    }

    [HttpPost]
    [Route("organization-unit/{orgUnitId}/roles:assign")]
    public async Task AssignRolesAsync(Guid orgUnitId, OrganizationUnitRoleAssignInput input)
    {
        await UpdateRoleRelationsAsync(orgUnitId, input.RoleIds, removeRelation: false);
    }

    [HttpPost]
    [Route("organization-unit/{orgUnitId}/roles:remove")]
    public async Task RemoveRolesAsync(Guid orgUnitId, OrganizationUnitRoleAssignInput input)
    {
        await UpdateRoleRelationsAsync(orgUnitId, input.RoleIds, removeRelation: true);
    }

    protected virtual async Task CheckCreateInputDtoAsync(OrganizationUnitCreateInput input)
    {
        var code = input.OrganizationUnitCode.Trim();
        var isExist = await _orgUnitRepository.IsAnyAsync(x => x.OrgUnitCode == code);
        if (isExist)
        {
            throw new UserFriendlyException(DeptConst.Exist);
        }
    }

    protected virtual async Task CheckUpdateInputDtoAsync(SysOrgUnitAggregateRoot entity, OrganizationUnitUpdateInput input)
    {
        var code = input.OrganizationUnitCode.Trim();
        var isExist = await _orgUnitRepository._DbQueryable
            .Where(x => x.Id != entity.Id)
            .AnyAsync(x => x.OrgUnitCode == code);
        if (isExist)
        {
            throw new UserFriendlyException(DeptConst.Exist);
        }
    }

    private static Guid NormalizeParentId(Guid? parentId)
    {
        return parentId is null || parentId == Guid.Empty ? Guid.Empty : parentId.Value;
    }

    private static OrganizationUnitGetOutputDto MapToOrganizationUnitGetOutputDto(SysOrgUnitAggregateRoot entity)
    {
        return new OrganizationUnitGetOutputDto
        {
            Id = entity.Id,
            State = entity.State,
            OrganizationUnitName = entity.OrgUnitName,
            OrganizationUnitCode = entity.OrgUnitCode,
            Leader = entity.Leader,
            Remark = entity.Remark,
            OrderNum = entity.OrderNum,
            ParentId = entity.ParentId
        };
    }

    private static OrganizationUnitGetListOutputDto MapToOrganizationUnitGetListOutputDto(SysOrgUnitAggregateRoot entity)
    {
        return new OrganizationUnitGetListOutputDto
        {
            Id = entity.Id,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            State = entity.State,
            OrganizationUnitName = entity.OrgUnitName,
            OrganizationUnitCode = entity.OrgUnitCode,
            Leader = entity.Leader,
            ParentId = entity.ParentId,
            Remark = entity.Remark,
            OrderNum = entity.OrderNum
        };
    }

    private static OrganizationUnitGetItemOutputDto MapToOrganizationUnitGetItemOutputDto(SysOrgUnitAggregateRoot entity)
    {
        return new OrganizationUnitGetItemOutputDto
        {
            Id = entity.Id,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            State = entity.State,
            OrganizationUnitName = entity.OrgUnitName,
            OrganizationUnitCode = entity.OrgUnitCode,
            Leader = entity.Leader,
            ParentId = entity.ParentId,
            Remark = entity.Remark,
            OrderNum = entity.OrderNum,
            Children = entity.Children?.Select(MapToOrganizationUnitGetItemOutputDto).ToList() ?? []
        };
    }

    private static OptionResponse<Guid> MapToOrganizationUnitOption(SysOrgUnitAggregateRoot entity)
    {
        return new OptionResponse<Guid>
        {
            value = entity.Id,
            label = entity.OrgUnitName,
            children = entity.Children?.Select(MapToOrganizationUnitOption).ToList() ?? []
        };
    }

    private async Task UpdateMemberDeptAsync(Guid orgUnitId, List<Guid> userIds, bool clearDept)
    {
        if (userIds.Count == 0)
        {
            return;
        }

        var orgUnitExists = await _orgUnitRepository._DbQueryable.Where(x => !x.IsDeleted).AnyAsync(x => x.Id == orgUnitId);
        if (!orgUnitExists)
        {
            throw new UserFriendlyException("组织单元不存在");
        }

        var targets = await _userRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => userIds.Contains(x.Id))
            .ToListAsync();

        foreach (var user in targets)
        {
            if (clearDept && user.DeptId != orgUnitId)
            {
                continue;
            }

            user.DeptId = clearDept ? null : orgUnitId;
            user.LastModificationTime = DateTime.UtcNow;
        }

        if (targets.Count > 0)
        {
            await _userRepository.UpdateRangeAsync(targets);
        }
    }

    private async Task UpdateRoleRelationsAsync(Guid orgUnitId, List<Guid> roleIds, bool removeRelation)
    {
        if (roleIds.Count == 0)
        {
            return;
        }

        var orgUnitExists = await _orgUnitRepository._DbQueryable.Where(x => !x.IsDeleted).AnyAsync(x => x.Id == orgUnitId);
        if (!orgUnitExists)
        {
            throw new UserFriendlyException("组织单元不存在");
        }

        var uniqueRoleIds = roleIds.Distinct().ToList();
        var roles = await _roleRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => uniqueRoleIds.Contains(x.Id))
            .ToListAsync();
        if (roles.Count == 0)
        {
            return;
        }

        var existingRelations = await _roleDeptRepository._DbQueryable
            .Where(x => uniqueRoleIds.Contains(x.RoleId))
            .ToListAsync();

        foreach (var role in roles)
        {
            var roleRelations = existingRelations.Where(x => x.RoleId == role.Id).ToList();
            var hasOrgUnitRelation = roleRelations.Any(x => x.DeptId == orgUnitId);

            if (removeRelation)
            {
                if (hasOrgUnitRelation)
                {
                    await _roleDeptRepository.DeleteAsync(x => x.RoleId == role.Id && x.DeptId == orgUnitId);
                }

                var remainingCount = roleRelations.Count(x => x.DeptId != orgUnitId);
                if (role.DataScope == DataScopeEnum.CUSTOM && remainingCount == 0)
                {
                    role.DataScope = DataScopeEnum.ALL;
                    await _roleRepository.UpdateAsync(role);
                }

                continue;
            }

            if (!hasOrgUnitRelation)
            {
                await _roleDeptRepository.InsertAsync(new SysRoleDeptEntity
                {
                    RoleId = role.Id,
                    DeptId = orgUnitId
                });
            }

            if (role.DataScope != DataScopeEnum.CUSTOM)
            {
                role.DataScope = DataScopeEnum.CUSTOM;
                await _roleRepository.UpdateAsync(role);
            }
        }
    }
}
