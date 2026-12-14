using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;
using Volo.Abp.Application.Dtos;
using LegacyMenuService = E.ABP.Framework.Rbac.Application.Contracts.IServices.IMenuService;
using NewMenuService = E.ABP.Modules.AdminManagement.Application.Contracts.IServices.IMenuService;

namespace E.ABP.Framework.Rbac.Web.Compatibility;

/// <summary>
/// Legacy RBAC menu service contract adapter.
/// Keeps old consumers resolving the service from DI during migration.
/// </summary>
public class LegacyMenuServiceAdapter : LegacyMenuService
{
    private readonly NewMenuService _inner;

    public LegacyMenuServiceAdapter(NewMenuService inner)
    {
        _inner = inner;
    }

    public Task<MenuGetOutputDto> GetAsync(Guid id)
    {
        return _inner.GetAsync(id);
    }

    public Task<PagedResultDto<MenuGetListOutputDto>> GetListAsync(MenuGetListInputVo input)
    {
        return _inner.GetListAsync(input);
    }

    public Task<MenuGetOutputDto> CreateAsync(MenuCreateInputVo input)
    {
        return _inner.CreateAsync(input);
    }

    public Task<MenuGetOutputDto> UpdateAsync(Guid id, MenuUpdateInputVo input)
    {
        return _inner.UpdateAsync(id, input);
    }

    public Task DeleteAsync(Guid id)
    {
        return _inner.DeleteAsync(id);
    }

    public Task<bool> DeleteAsync(IEnumerable<Guid> ids)
    {
        return _inner.DeleteAsync(ids);
    }

    public Task<List<MenuGetListOutputDto>> GetListRoleIdAsync(Guid roleId)
    {
        return _inner.GetListRoleIdAsync(roleId);
    }

    public Task<List<OptionResponse<Guid>>> GetOptionsAsync(bool onlyParent = false)
    {
        return _inner.GetOptionsAsync(onlyParent);
    }

    public Task<List<MenuGetListOutputDto>> GetAllListAsync(MenuGetListInputVo input)
    {
        return _inner.GetAllListAsync(input);
    }
}
