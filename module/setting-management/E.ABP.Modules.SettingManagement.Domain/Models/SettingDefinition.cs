using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.SettingManagement.Domain.Models;

[SugarTable("sys_setting_management")]
public class SettingDefinition
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string SettingName { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public string SettingKey { get; set; } = string.Empty;

    public string SettingValue { get; set; } = string.Empty;

    public string? SettingType { get; set; }

    public Guid GroupId { get; set; }

    public string? Description { get; set; }

    public string? DefaultValue { get; set; }

    public bool IsInherited { get; set; } = true;

    public bool IsVisibleToClients { get; set; }

    public string? AllowedScopes { get; set; }

    public int OrderNum { get; set; }

    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public bool IsSensitive { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
