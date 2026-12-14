namespace E.ABP.Framework.DbMigrator.Etos;

public class TenantDbMigrationFailedEto
{
    public Guid RequestId { get; set; }

    public Guid? TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public DateTimeOffset FailedAt { get; set; } = DateTimeOffset.UtcNow;

    public string ErrorMessage { get; set; } = string.Empty;
}
