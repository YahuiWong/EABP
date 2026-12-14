using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class ChangeSubscriptionStatusInput
{
    public Guid TenantId { get; set; }

    public SubscriptionStatus Status { get; set; }
}
