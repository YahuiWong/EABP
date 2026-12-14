using SqlSugar;

namespace E.ABP.Modules.PaymentManagement.Domain.Models;

[SugarTable("sys_payment_webhook_log")]
public class PaymentWebhookLog
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string EventName { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? ExternalTradeNo { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Signature { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Timestamp { get; set; }

    public bool IsSignatureValid { get; set; } = true;

    public string Payload { get; set; } = string.Empty;

    public bool IsHandled { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? ResultMessage { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
