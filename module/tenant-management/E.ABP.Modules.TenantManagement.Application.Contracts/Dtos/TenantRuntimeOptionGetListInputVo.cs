namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantRuntimeOptionGetListInputVo
{
    public Guid TenantId { get; set; }

    public string? OptionGroup { get; set; }

    public bool? IsEnabled { get; set; }
}
