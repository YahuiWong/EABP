namespace E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;

public class SetFeatureValueInput
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }
}
