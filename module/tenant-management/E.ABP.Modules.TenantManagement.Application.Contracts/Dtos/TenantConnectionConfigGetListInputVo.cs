namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantConnectionConfigGetListInputVo
{
    public Guid TenantId { get; set; }

    public string? ServiceName { get; set; }

    public string? ConnectionName { get; set; }

    public bool? IsEnabled { get; set; }
}
