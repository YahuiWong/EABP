namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitUpdateInput
{
    public bool State { get; set; }

    public string OrganizationUnitName { get; set; } = string.Empty;

    public string OrganizationUnitCode { get; set; } = string.Empty;

    public string? Leader { get; set; }

    public Guid? ParentId { get; set; } = Guid.Empty;

    public string? Remark { get; set; }

    public int OrderNum { get; set; }
}
