namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;

public class RenderTextTemplateInput
{
    public string TemplateName { get; set; } = string.Empty;

    public string? CultureName { get; set; }

    public Dictionary<string, string>? Model { get; set; }
}
