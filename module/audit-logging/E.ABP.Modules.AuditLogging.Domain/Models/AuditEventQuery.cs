using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;

namespace E.ABP.Modules.AuditLogging.Domain.Models;

public class AuditEventQuery
{
    public AuditEventType? EventType { get; set; }

    public string? UserName { get; set; }

    public string? ClientIp { get; set; }

    public Guid? TenantId { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public int SkipCount { get; set; } = 0;

    public int MaxResultCount { get; set; } = 20;
}
