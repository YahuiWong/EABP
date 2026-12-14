namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantRuntimeOptionCreateInputVo
{
    public Guid TenantId { get; set; }

    public string OptionGroup { get; set; } = "General";

    public string OptionKey { get; set; } = string.Empty;

    public string OptionValue { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public string? Description { get; set; }
}
