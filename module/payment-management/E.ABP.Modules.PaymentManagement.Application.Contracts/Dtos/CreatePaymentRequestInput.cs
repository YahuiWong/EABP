namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class CreatePaymentRequestInput
{
    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public decimal? Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string Provider { get; set; } = "Mock";
}
