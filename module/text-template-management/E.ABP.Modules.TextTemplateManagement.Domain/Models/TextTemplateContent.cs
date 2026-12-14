using SqlSugar;

namespace E.ABP.Modules.TextTemplateManagement.Domain.Models;

[SugarTable("sys_text_template_content")]
public class TextTemplateContent
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string TemplateName { get; set; } = string.Empty;

    public string CultureName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsInlineLocalized { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
