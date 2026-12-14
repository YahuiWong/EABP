using SqlSugar;

namespace E.ABP.Modules.BpmManagement.Domain.Models;

[SugarTable("sys_bpm_process_definition")]
public class BpmProcessDefinition
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
