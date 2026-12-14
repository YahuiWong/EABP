using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.PaymentManagement.Domain.Models;

[SugarTable("sys_payment_request")]
public class PaymentRequest
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string OrderNo { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? UserId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string Provider { get; set; } = "Mock";

    public PaymentRequestStatus Status { get; set; } = PaymentRequestStatus.Pending;

    [SugarColumn(IsNullable = true)]
    public string? ExternalTradeNo { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? CallbackPayload { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? FailReason { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? PaidTime { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
