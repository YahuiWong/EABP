namespace E.ABP.Framework.DbMigrator.Etos;

public class TenantDbMigrationRequestedEto
{
    public Guid RequestId { get; set; } = Guid.NewGuid();

    public Guid? TenantId { get; set; }

    public string? TenantName { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Mode { get; set; } = DbMigrationMode.All;

    public List<string> ModuleNames { get; set; } = [];

    public string? TargetVersion { get; set; }

    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;

    public string? TriggeredBy { get; set; }
}

public static class DbMigrationMode
{
    public const string CodeFirst = "CodeFirst";

    public const string Script = "Script";

    public const string All = "All";
}
