using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitRoleGetListOutputDto : EntityDto<Guid>
{
    public string? RoleName { get; set; }

    public string? RoleCode { get; set; }

    public int DataScope { get; set; }

    public bool State { get; set; }

    public int OrderNum { get; set; }

    public DateTime CreationTime { get; set; }
}
