namespace E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;

public class FeatureValueDto
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public bool IsOverridden { get; set; }

    public Guid? TenantId { get; set; }
}
