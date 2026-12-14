namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class PaymentWebhookLogDto
{
    public Guid Id { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string EventName { get; set; } = string.Empty;

    public string? ExternalTradeNo { get; set; }

    public string? Signature { get; set; }

    public string? Timestamp { get; set; }

    public bool IsSignatureValid { get; set; }

    public string Payload { get; set; } = string.Empty;

    public bool IsHandled { get; set; }

    public string? ResultMessage { get; set; }

    public DateTime CreationTime { get; set; }
}
