using SqlSugar;

namespace E.ABP.Modules.SaasManagement.Domain.Models;

[SugarTable("sys_tenant_usage")]
public class TenantUsage
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid TenantId { get; set; }

    public int UsedUsers { get; set; }

    public int UsedStorageGb { get; set; }

    public long UsedApiCalls { get; set; }

    public DateTime LastReportTime { get; set; } = DateTime.UtcNow;
}
