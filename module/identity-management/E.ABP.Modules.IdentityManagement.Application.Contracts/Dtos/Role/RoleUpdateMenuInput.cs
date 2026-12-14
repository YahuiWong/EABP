namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;

public class RoleUpdateMenuInput
{
    public Guid roleId { get; set; }
    
    public List<Guid> menuIds { get; set; }
}