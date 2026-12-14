namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;

public class RenderedTextTemplateDto
{
    public string TemplateName { get; set; } = string.Empty;

    public string CultureName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsFallback { get; set; }
}
