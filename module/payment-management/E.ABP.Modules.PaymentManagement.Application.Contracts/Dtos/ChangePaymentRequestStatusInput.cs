namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class ChangePaymentRequestStatusInput
{
    public Guid PaymentRequestId { get; set; }

    public string? ExternalTradeNo { get; set; }

    public string? Reason { get; set; }
}
