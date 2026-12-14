using SqlSugar;

namespace E.ABP.Modules.PaymentManagement.Domain.Models;

[SugarTable("sys_payment_plan")]
public class PaymentPlan
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingCycle { get; set; } = "Monthly";

    public bool IsEnabled { get; set; } = true;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
