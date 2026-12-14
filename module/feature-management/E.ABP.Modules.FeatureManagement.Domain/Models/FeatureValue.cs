using SqlSugar;

namespace E.ABP.Modules.FeatureManagement.Domain.Models;

[SugarTable("sys_feature_value")]
public class FeatureValue
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public string Value { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime? LastModificationTime { get; set; }
}
