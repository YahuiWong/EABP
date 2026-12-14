using SqlSugar;

namespace E.ABP.Modules.LanguageManagement.Domain.Models;

[SugarTable("sys_language_text")]
public class LanguageTextEntry
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Resource { get; set; } = "Default";

    public string Culture { get; set; } = "en";

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
