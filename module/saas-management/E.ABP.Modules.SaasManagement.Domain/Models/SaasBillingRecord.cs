using SqlSugar;

namespace E.ABP.Modules.SaasManagement.Domain.Models;

[SugarTable("sys_saas_billing_record")]
public class SaasBillingRecord
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingPeriod { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
