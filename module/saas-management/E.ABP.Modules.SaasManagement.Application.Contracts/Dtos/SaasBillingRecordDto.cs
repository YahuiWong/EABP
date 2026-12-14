using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class SaasBillingRecordDto : EntityDto<Guid>
{
    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingPeriod { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }
}
