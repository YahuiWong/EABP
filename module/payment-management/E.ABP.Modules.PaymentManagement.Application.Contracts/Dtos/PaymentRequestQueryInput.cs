using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class PaymentRequestQueryInput
{
    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public PaymentRequestStatus? Status { get; set; }

    public string? Keyword { get; set; }
}
