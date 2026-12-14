namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantUpdateInputVo
{
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public string? Description { get; set; }
}
