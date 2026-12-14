using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;

namespace E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;

public class CreateAuditEventInput
{
    public AuditEventType EventType { get; set; } = AuditEventType.Business;

    public AuditSeverity Severity { get; set; } = AuditSeverity.Info;

    public string Action { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string? ClientIp { get; set; }

    public string? ClientLocation { get; set; }

    public string? UserAgent { get; set; }

    public string? RequestMethod { get; set; }

    public string? RequestPath { get; set; }

    public string? Payload { get; set; }

    public string? Result { get; set; }

    public bool IsSuccess { get; set; } = true;

    public DateTime? CreationTime { get; set; }
}
