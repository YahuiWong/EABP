using Volo.Abp.Application.Services;
using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    /// <summary>
    /// Role服务抽象
    /// </summary>
    public interface IRoleService : IEABPCrudAppService<RoleGetOutputDto, RoleGetListOutputDto, Guid, RoleGetListInputVo, RoleCreateInputVo, RoleUpdateInputVo>
    {
        Task UpdateDataScopeAsync(UpdateDataScopeInput input);
        Task<PagedResultDto<UserGetListOutputDto>> GetAuthUserByRoleIdAsync(Guid roleId, bool isAllocated, RoleAuthUserGetListInput input);
        Task CreateAuthUserAsync(RoleAuthUserCreateOrDeleteInput input);
        Task DeleteAuthUserAsync(RoleAuthUserCreateOrDeleteInput input);
        Task<List<Guid>> GetMenuidsAsync(Guid roleId);
        Task<bool> UpdateMenus(Guid roleid, List<Guid> menuids);
        Task<List<OptionResponse<Guid>>> GetOptionsAsync();
    }
}
