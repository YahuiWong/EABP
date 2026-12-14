using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Ddd.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

/// <summary>
/// Organization Unit 服务抽象。
/// 第一批先复用 Dept 语义与 CRUD 能力，稳定独立的 HTTP surface。
/// </summary>
public interface IOrganizationUnitService : IEABPCrudAppService<
    OrganizationUnitGetOutputDto,
    OrganizationUnitGetListOutputDto,
    Guid,
    OrganizationUnitGetListInput,
    OrganizationUnitCreateInput,
    OrganizationUnitUpdateInput>
{
    Task<List<OrganizationUnitGetItemOutputDto>> GetAllListAsync([FromQuery] OrganizationUnitGetListInput input);

    Task<List<OptionResponse<Guid>>> GetOptionsAsync();

    Task<PagedResultDto<OrganizationUnitMemberGetListOutputDto>> GetMemberListAsync(
        [FromRoute] Guid orgUnitId,
        [FromQuery] OrganizationUnitMemberGetListInput input);

    Task AssignMembersAsync([FromRoute] Guid orgUnitId, [FromBody] OrganizationUnitMemberAssignInput input);

    Task RemoveMembersAsync([FromRoute] Guid orgUnitId, [FromBody] OrganizationUnitMemberAssignInput input);

    Task<PagedResultDto<OrganizationUnitRoleGetListOutputDto>> GetRoleListAsync(
        [FromRoute] Guid orgUnitId,
        [FromQuery] OrganizationUnitRoleGetListInput input);

    Task AssignRolesAsync([FromRoute] Guid orgUnitId, [FromBody] OrganizationUnitRoleAssignInput input);

    Task RemoveRolesAsync([FromRoute] Guid orgUnitId, [FromBody] OrganizationUnitRoleAssignInput input);
}
