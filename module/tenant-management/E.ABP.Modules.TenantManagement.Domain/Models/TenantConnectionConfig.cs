using SqlSugar;

namespace E.ABP.Modules.TenantManagement.Domain.Models;

[SugarTable("sys_tenant_connection_config")]
public class TenantConnectionConfig
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string? ServiceName { get; set; }

    public string ConnectionName { get; set; } = string.Empty;

    public string ConnectionString { get; set; } = string.Empty;

    public string? DbType { get; set; }

    public bool IsEnabled { get; set; } = true;

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
