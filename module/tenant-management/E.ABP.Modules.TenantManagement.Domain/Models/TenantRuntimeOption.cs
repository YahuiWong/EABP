using SqlSugar;

namespace E.ABP.Modules.TenantManagement.Domain.Models;

[SugarTable("sys_tenant_runtime_option")]
public class TenantRuntimeOption
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string OptionGroup { get; set; } = "General";

    public string OptionKey { get; set; } = string.Empty;

    public string OptionValue { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
