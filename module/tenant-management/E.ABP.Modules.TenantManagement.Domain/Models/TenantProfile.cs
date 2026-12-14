using SqlSugar;

namespace E.ABP.Modules.TenantManagement.Domain.Models;

[SugarTable("sys_tenant_profile")]
public class TenantProfile
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
