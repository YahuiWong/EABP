namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class HandlePaymentWebhookInput
{
    public string Provider { get; set; } = string.Empty;

    public string EventName { get; set; } = string.Empty;

    public string? ExternalTradeNo { get; set; }

    public string? Signature { get; set; }

    public string? Timestamp { get; set; }

    public string Payload { get; set; } = string.Empty;

    public string? OrderNo { get; set; }

    public bool IsSuccess { get; set; }

    public string? Message { get; set; }
}
