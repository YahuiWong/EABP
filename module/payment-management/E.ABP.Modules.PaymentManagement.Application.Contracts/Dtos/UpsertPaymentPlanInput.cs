namespace E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;

public class UpsertPaymentPlanInput
{
    public Guid? Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingCycle { get; set; } = "Monthly";

    public bool IsEnabled { get; set; } = true;

    public string? Description { get; set; }
}
