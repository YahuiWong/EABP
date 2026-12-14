using SqlSugar;

namespace E.ABP.Modules.OpenIddictManagement.Domain.Models;

[SugarTable("sys_openiddict_scope")]
public class OpenIddictScope
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? ResourcesJson { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
