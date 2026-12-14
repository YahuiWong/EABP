namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantConnectionConfigCreateInputVo
{
    public Guid TenantId { get; set; }

    public string? ServiceName { get; set; }

    public string ConnectionName { get; set; } = string.Empty;

    public string ConnectionString { get; set; } = string.Empty;

    public string? DbType { get; set; }

    public bool IsEnabled { get; set; } = true;

    public string? Description { get; set; }
}
