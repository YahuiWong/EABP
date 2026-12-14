using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;

public class AuditQueryInput : PagedAndSortedResultRequestDto
{
    public AuditEventType? EventType { get; set; }

    public string? UserName { get; set; }

    public string? ClientIp { get; set; }

    public Guid? TenantId { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }
}
