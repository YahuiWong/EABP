namespace E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;

public class FeatureDefinitionDto
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string DefaultValue { get; set; } = string.Empty;
}
