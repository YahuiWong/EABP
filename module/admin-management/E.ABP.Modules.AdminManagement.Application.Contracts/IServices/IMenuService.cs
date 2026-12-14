using Volo.Abp.Application.Services;
using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;

namespace E.ABP.Modules.AdminManagement.Application.Contracts.IServices
{
    /// <summary>
    /// Menu服务抽象
    /// </summary>
    public interface IMenuService : IEABPCrudAppService<MenuGetOutputDto, MenuGetListOutputDto, Guid, MenuGetListInputVo, MenuCreateInputVo, MenuUpdateInputVo>
    {
        Task<List<MenuGetListOutputDto>> GetListRoleIdAsync(Guid roleId);
        Task<List<OptionResponse<Guid>>> GetOptionsAsync(bool onlyParent = false);
        Task<List<MenuGetListOutputDto>> GetAllListAsync(MenuGetListInputVo input);
    }
}
