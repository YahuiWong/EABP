using SqlSugar;

namespace E.ABP.Modules.SettingManagement.Domain.Models;

[SugarTable("sys_setting_group")]
public class SettingGroup
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string GroupName { get; set; } = string.Empty;

    public string GroupKey { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Sort { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
