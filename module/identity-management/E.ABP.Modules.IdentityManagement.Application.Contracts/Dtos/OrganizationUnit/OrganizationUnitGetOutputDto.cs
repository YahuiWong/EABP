using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitGetOutputDto : EntityDto<Guid>
{
    public bool State { get; set; }

    public string OrganizationUnitName { get; set; } = string.Empty;

    public string OrganizationUnitCode { get; set; } = string.Empty;

    public string? Leader { get; set; }

    public string? Remark { get; set; }

    public int OrderNum { get; set; }

    public Guid ParentId { get; set; }
}
