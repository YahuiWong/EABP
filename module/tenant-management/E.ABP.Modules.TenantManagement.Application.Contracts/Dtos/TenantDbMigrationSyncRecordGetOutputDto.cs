namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantDbMigrationSyncRecordGetOutputDto
{
    public Guid Id { get; set; }

    public Guid RequestId { get; set; }

    public Guid TenantId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string Mode { get; set; } = string.Empty;

    public List<string> ModuleNames { get; set; } = [];

    public string? TargetVersion { get; set; }

    public string? CurrentVersion { get; set; }

    public string Status { get; set; } = string.Empty;

    public int RetryCount { get; set; }

    public Guid? RetryOfRequestId { get; set; }

    public string? TriggeredBy { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? LastStage { get; set; }

    public string? LastMessage { get; set; }

    public string? LastError { get; set; }

    public DateTime? LastModificationTime { get; set; }
}
