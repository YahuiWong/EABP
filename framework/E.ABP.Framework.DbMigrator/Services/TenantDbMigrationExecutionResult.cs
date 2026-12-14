namespace E.ABP.Framework.DbMigrator.Services;

public class TenantDbMigrationExecutionResult
{
    public bool Skipped { get; set; }

    public int AppliedScriptCount { get; set; }

    public int AppliedSeedCount { get; set; }

    public string? CurrentVersion { get; set; }
}
