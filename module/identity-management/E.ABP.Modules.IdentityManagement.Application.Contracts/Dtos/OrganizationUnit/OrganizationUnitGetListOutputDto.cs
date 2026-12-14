using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitGetListOutputDto : EntityDto<Guid>
{
    public DateTime CreationTime { get; set; } = DateTime.Now;

    public Guid? CreatorId { get; set; }

    public bool State { get; set; }

    public string OrganizationUnitName { get; set; } = string.Empty;

    public string OrganizationUnitCode { get; set; } = string.Empty;

    public string? Leader { get; set; }

    public Guid ParentId { get; set; }

    public string? Remark { get; set; }

    public int OrderNum { get; set; }
}

public class OrganizationUnitGetItemOutputDto : EntityDto<Guid>
{
    public DateTime CreationTime { get; set; } = DateTime.Now;

    public Guid? CreatorId { get; set; }

    public bool State { get; set; }

    public string OrganizationUnitName { get; set; } = string.Empty;

    public string OrganizationUnitCode { get; set; } = string.Empty;

    public string? Leader { get; set; }

    public Guid ParentId { get; set; }

    public string? Remark { get; set; }

    public int OrderNum { get; set; }

    public List<OrganizationUnitGetItemOutputDto> Children { get; set; } = [];
}
