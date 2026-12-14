namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;

public class OrganizationUnitMemberAssignInput
{
    public List<Guid> UserIds { get; set; } = [];
}
