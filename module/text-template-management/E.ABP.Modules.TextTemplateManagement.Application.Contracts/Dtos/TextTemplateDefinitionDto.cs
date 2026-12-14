namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;

public class TextTemplateDefinitionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsLayout { get; set; }

    public string? Layout { get; set; }

    public List<string> AllowedVariables { get; set; } = [];

    public string DefaultCultureName { get; set; } = "zh-Hans";

    public DateTime LastModificationTime { get; set; }
}
