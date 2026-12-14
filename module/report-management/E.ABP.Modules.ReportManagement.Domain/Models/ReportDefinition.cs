using SqlSugar;

namespace E.ABP.Modules.ReportManagement.Domain.Models;

[SugarTable("sys_report_definition")]
public class ReportDefinition
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
