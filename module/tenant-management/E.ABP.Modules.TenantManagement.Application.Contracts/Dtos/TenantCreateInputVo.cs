namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantCreateInputVo
{
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string? Description { get; set; }
}
