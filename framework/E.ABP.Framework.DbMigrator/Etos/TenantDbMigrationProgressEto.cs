namespace E.ABP.Framework.DbMigrator.Etos;

public class TenantDbMigrationProgressEto
{
    public Guid RequestId { get; set; }

    public Guid? TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Stage { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
