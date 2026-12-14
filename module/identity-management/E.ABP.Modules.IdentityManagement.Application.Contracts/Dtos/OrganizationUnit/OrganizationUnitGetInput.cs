using E.ABP.Framework.Ddd;
using E.ABP.Framework.Ddd.Application.Contracts;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitGetListInput : PagedAllResultRequestDto
{
    public Guid Id { get; set; }

    public bool? State { get; set; }

    public string? OrganizationUnitName { get; set; }

    public string? OrganizationUnitCode { get; set; }

    public string? Leader { get; set; }
}
