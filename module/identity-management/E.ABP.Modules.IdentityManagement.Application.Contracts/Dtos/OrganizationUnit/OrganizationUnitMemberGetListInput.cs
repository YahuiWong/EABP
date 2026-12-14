using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitMemberGetListInput : PagedResultRequestDto
{
    public string? Keyword { get; set; }
}
