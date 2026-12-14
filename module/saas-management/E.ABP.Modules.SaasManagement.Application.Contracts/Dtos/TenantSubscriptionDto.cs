using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class TenantSubscriptionDto : EntityDto<Guid>
{
    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public SubscriptionStatus Status { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public bool AutoRenew { get; set; }

    public DateTime LastModificationTime { get; set; }
}
