namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantDbMigrationRequestOutputDto
{
    public Guid SyncRecordId { get; set; }

    public Guid RequestId { get; set; }

    public Guid TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Mode { get; set; } = string.Empty;

    public DateTimeOffset RequestedAt { get; set; }

    public int RetryCount { get; set; }

    public Guid? RetryOfRequestId { get; set; }
}
