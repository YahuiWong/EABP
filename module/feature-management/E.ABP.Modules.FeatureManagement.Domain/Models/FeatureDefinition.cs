using SqlSugar;

namespace E.ABP.Modules.FeatureManagement.Domain.Models;

[SugarTable("sys_feature_definition")]
public class FeatureDefinition
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string DefaultValue { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
