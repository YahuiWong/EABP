namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class UpsertSaasPlanInput
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingCycle { get; set; } = "Monthly";

    public int MaxUsers { get; set; } = 10;

    public int MaxStorageGb { get; set; } = 10;

    public long MaxApiCalls { get; set; } = 100000;

    public bool IsEnabled { get; set; } = true;
}
