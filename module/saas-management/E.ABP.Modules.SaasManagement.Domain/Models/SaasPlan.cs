using SqlSugar;

namespace E.ABP.Modules.SaasManagement.Domain.Models;

[SugarTable("sys_saas_plan")]
public class SaasPlan
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingCycle { get; set; } = "Monthly";

    public int MaxUsers { get; set; } = 10;

    public int MaxStorageGb { get; set; } = 10;

    public long MaxApiCalls { get; set; } = 100000;

    public bool IsEnabled { get; set; } = true;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
