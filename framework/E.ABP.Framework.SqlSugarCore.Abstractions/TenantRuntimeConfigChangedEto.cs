namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public class TenantRuntimeConfigChangedEto
{
    public Guid? TenantId { get; set; }

    public string? TenantName { get; set; }

    public string? Reason { get; set; }

    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
}
