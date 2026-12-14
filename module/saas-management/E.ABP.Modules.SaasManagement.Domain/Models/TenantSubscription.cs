using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.SaasManagement.Domain.Models;

[SugarTable("sys_tenant_subscription")]
public class TenantSubscription
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

    public DateTime StartTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? EndTime { get; set; }

    public bool AutoRenew { get; set; } = true;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
