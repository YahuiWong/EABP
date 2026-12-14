using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class PaymentRequestDto
{
    public Guid Id { get; set; }

    public string OrderNo { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string Provider { get; set; } = "Mock";

    public PaymentRequestStatus Status { get; set; }

    public string? ExternalTradeNo { get; set; }

    public string? FailReason { get; set; }

    public DateTime? PaidTime { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime LastModificationTime { get; set; }
}
