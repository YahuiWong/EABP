namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts.Dtos;

public class TextTemplateContentDto
{
    public Guid Id { get; set; }

    public string TemplateName { get; set; } = string.Empty;

    public string CultureName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsInlineLocalized { get; set; }

    public DateTime LastModificationTime { get; set; }
}
