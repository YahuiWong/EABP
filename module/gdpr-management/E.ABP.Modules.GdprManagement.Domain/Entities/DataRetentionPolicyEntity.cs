using SqlSugar;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Modules.GdprManagement.Domain.Entities;

[SugarTable("gdpr_retention_policy")]
public class DataRetentionPolicyEntity : AggregateRoot<Guid>
{
    public string CategoryName { get; protected set; } = default!;
    public int RetentionDays { get; protected set; } // -1 = never purge, 0 = immediate
    public string ActionOnExpiry { get; protected set; } = "Anonymize"; // "Anonymize" or "Delete"
    public bool IsActive { get; set; } = true;

    public DataRetentionPolicyEntity()
    {
    }

    private DataRetentionPolicyEntity(
        Guid id,
        string categoryName,
        int retentionDays,
        string actionOnExpiry = "Anonymize")
    {
        Id = id;
        CategoryName = categoryName;
        RetentionDays = retentionDays;
        ActionOnExpiry = actionOnExpiry;
    }

    public static DataRetentionPolicyEntity Create(
        Guid id,
        string categoryName,
        int retentionDays,
        string actionOnExpiry = "Anonymize")
    {
        return new DataRetentionPolicyEntity(id, categoryName, retentionDays, actionOnExpiry);
    }

    public void Update(int? retentionDays = null, string? actionOnExpiry = null)
    {
        if (retentionDays.HasValue)
            RetentionDays = retentionDays.Value;
        if (!string.IsNullOrWhiteSpace(actionOnExpiry))
            ActionOnExpiry = actionOnExpiry;
    }
}
