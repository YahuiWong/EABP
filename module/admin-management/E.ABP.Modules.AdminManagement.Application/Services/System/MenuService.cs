using SqlSugar;
using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;
using E.ABP.Modules.AdminManagement.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Modules.AdminManagement.Application.Services.System;

/// <summary>
/// Menu服务实现（由 AdminManagement 模块承载）
/// </summary>
public class MenuService : EABPCrudAppService<SysMenuAggregateRoot, MenuGetOutputDto, MenuGetListOutputDto, Guid, MenuGetListInputVo, MenuCreateInputVo, MenuUpdateInputVo>,
    IMenuService
{
    private static readonly Guid RootMenuId = Guid.Empty;
    private readonly ISqlSugarRepository<SysMenuAggregateRoot, Guid> _repository;
    private readonly IObjectMapper _mapper;

    public MenuService(ISqlSugarRepository<SysMenuAggregateRoot, Guid> repository, IObjectMapper mapper) : base(repository)
    {
        _repository = repository;
        _mapper = mapper;
    }

    [Permission("system:menu:list")]
    public override async Task<PagedResultDto<MenuGetListOutputDto>> GetListAsync(MenuGetListInputVo input)
    {
        var query = _repository._DbQueryable
            .Where(x => !x.IsDeleted)
            .WhereIF(!string.IsNullOrWhiteSpace(input.MenuName), x => x.MenuName.Contains(input.MenuName!))
            .WhereIF(input.State.HasValue, x => x.State == input.State!.Value);

        var total = await query.CountAsync();
        var entities = await query
            .OrderByDescending(x => x.OrderNum)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToListAsync();

        return new PagedResultDto<MenuGetListOutputDto>(total, await MapToGetListOutputDtosAsync(entities));
    }

    [Permission("system:menu:add")]
    public override Task<MenuGetOutputDto> CreateAsync(MenuCreateInputVo input)
    {
        return base.CreateAsync(input);
    }

    [Permission("system:menu:edit")]
    public override Task<MenuGetOutputDto> UpdateAsync(Guid id, MenuUpdateInputVo input)
    {
        return base.UpdateAsync(id, input);
    }

    [Permission("system:menu:query")]
    public override Task<MenuGetOutputDto> GetAsync(Guid id)
    {
        return base.GetAsync(id);
    }

    [Permission("system:menu:remove")]
    public override Task<bool> DeleteAsync(IEnumerable<Guid> ids)
    {
        return base.DeleteAsync(ids);
    }

    [Permission("system:menu:query")]
    public async Task<List<MenuGetListOutputDto>> GetListRoleIdAsync(Guid roleId)
    {
        var entities = await _repository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(m => SqlFunc.Subqueryable<SysRoleMenuEntity>().Where(rm => rm.RoleId == roleId && rm.MenuId == m.Id).Any())
            .ToListAsync();

        return await MapToGetListOutputDtosAsync(entities);
    }

    [Permission("system:menu:query")]
    public async Task<List<OptionResponse<Guid>>> GetOptionsAsync(bool onlyParent = false)
    {
        var query = _repository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => x.State);

        if (onlyParent)
        {
            query = query.Where(x => x.MenuType == MenuTypeEnum.Catalogue || x.MenuType == MenuTypeEnum.Menu);
        }

        var entities = await query
            .OrderByDescending(x => x.OrderNum)
            .ToTreeAsync(m => m.Children, m => m.ParentId, RootMenuId);

        return _mapper.Map<List<SysMenuAggregateRoot>, List<OptionResponse<Guid>>>(entities);
    }

    [Permission("system:menu:list")]
    public async Task<List<MenuGetListOutputDto>> GetAllListAsync(MenuGetListInputVo input)
    {
        var allMenus = await _repository._DbQueryable
            .Where(x => !x.IsDeleted)
            .WhereIF(input.State.HasValue, x => x.State == input.State!.Value)
            .OrderByDescending(x => x.OrderNum)
            .ToListAsync();

        var filteredMenus = ApplyTreeFilter(allMenus, input.MenuName);
        var tree = BuildTree(filteredMenus);
        return _mapper.Map<List<SysMenuAggregateRoot>, List<MenuGetListOutputDto>>(tree);
    }

    private static List<SysMenuAggregateRoot> ApplyTreeFilter(IReadOnlyList<SysMenuAggregateRoot> source, string? menuName)
    {
        if (string.IsNullOrWhiteSpace(menuName))
        {
            return source.ToList();
        }

        var keyword = menuName.Trim();
        var indexById = source.ToDictionary(x => x.Id);
        var includeIds = new HashSet<Guid>();

        var matched = source
            .Where(x => !string.IsNullOrWhiteSpace(x.MenuName) &&
                        x.MenuName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var node in matched)
        {
            includeIds.Add(node.Id);
            IncludeAncestors(node.ParentId, indexById, includeIds);
            IncludeDescendants(node.Id, source, includeIds);
        }

        return source.Where(x => includeIds.Contains(x.Id)).ToList();
    }

    private static void IncludeAncestors(
        Guid parentId,
        IReadOnlyDictionary<Guid, SysMenuAggregateRoot> indexById,
        ISet<Guid> includeIds)
    {
        var currentParentId = parentId;
        while (currentParentId != RootMenuId && indexById.TryGetValue(currentParentId, out var parent))
        {
            if (!includeIds.Add(parent.Id))
            {
                break;
            }

            currentParentId = parent.ParentId;
        }
    }

    private static void IncludeDescendants(
        Guid parentId,
        IEnumerable<SysMenuAggregateRoot> source,
        ISet<Guid> includeIds)
    {
        var children = source.Where(x => x.ParentId == parentId).ToList();
        foreach (var child in children)
        {
            if (includeIds.Add(child.Id))
            {
                IncludeDescendants(child.Id, source, includeIds);
            }
        }
    }

    private static List<SysMenuAggregateRoot> BuildTree(IReadOnlyList<SysMenuAggregateRoot> source)
    {
        var childrenLookup = source
            .GroupBy(x => x.ParentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.OrderNum).ToList());

        foreach (var node in source)
        {
            node.Children = childrenLookup.TryGetValue(node.Id, out var children)
                ? children
                : new List<SysMenuAggregateRoot>();
        }

        return childrenLookup.TryGetValue(RootMenuId, out var roots)
            ? roots
            : new List<SysMenuAggregateRoot>();
    }
}
