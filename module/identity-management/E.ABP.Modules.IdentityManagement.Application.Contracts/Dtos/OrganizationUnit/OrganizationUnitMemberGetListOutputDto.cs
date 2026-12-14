using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitMemberGetListOutputDto : EntityDto<Guid>
{
    public string UserName { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? Nick { get; set; }

    public long? Phone { get; set; }

    public bool State { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public string? OrganizationUnitName { get; set; }

    public DateTime CreationTime { get; set; }
}
