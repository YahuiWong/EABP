namespace E.ABP.Framework.DbMigrator.Etos;

public class TenantDbMigrationCompletedEto
{
    public Guid RequestId { get; set; }

    public Guid? TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public DateTimeOffset CompletedAt { get; set; } = DateTimeOffset.UtcNow;

    public int AppliedScriptCount { get; set; }

    public int AppliedSeedCount { get; set; }

    public string? CurrentVersion { get; set; }
}
