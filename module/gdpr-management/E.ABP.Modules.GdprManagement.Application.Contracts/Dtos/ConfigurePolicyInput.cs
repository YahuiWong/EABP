namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

public class ConfigurePolicyInput
{
    public string CategoryName { get; set; } = default!;
    public int RetentionDays { get; set; }
    public string ActionOnExpiry { get; set; } = "Anonymize";
}
