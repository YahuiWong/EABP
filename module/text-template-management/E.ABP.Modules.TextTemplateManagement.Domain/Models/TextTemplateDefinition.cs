using SqlSugar;

namespace E.ABP.Modules.TextTemplateManagement.Domain.Models;

[SugarTable("sys_text_template_definition")]
public class TextTemplateDefinition
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    public bool IsLayout { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Layout { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? AllowedVariablesJson { get; set; }

    public string DefaultCultureName { get; set; } = "zh-Hans";

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
