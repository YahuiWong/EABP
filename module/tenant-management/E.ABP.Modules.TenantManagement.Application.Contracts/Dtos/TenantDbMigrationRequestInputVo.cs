namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantDbMigrationRequestInputVo
{
    public Guid TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Mode { get; set; } = "All";

    public List<string> ModuleNames { get; set; } = [];

    public string? TargetVersion { get; set; }
}
