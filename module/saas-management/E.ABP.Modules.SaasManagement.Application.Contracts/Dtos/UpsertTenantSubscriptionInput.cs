using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class UpsertTenantSubscriptionInput
{
    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

    public DateTime StartTime { get; set; } = DateTime.UtcNow;

    public DateTime? EndTime { get; set; }

    public bool AutoRenew { get; set; } = true;
}
