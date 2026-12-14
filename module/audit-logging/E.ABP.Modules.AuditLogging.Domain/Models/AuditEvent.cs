using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.AuditLogging.Domain.Models;

[SugarTable("sys_audit_event")]
public class AuditEvent
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public AuditEventType EventType { get; set; } = AuditEventType.Business;

    public AuditSeverity Severity { get; set; } = AuditSeverity.Info;

    public string Action { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? UserName { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? UserId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? ClientIp { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? ClientLocation { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? UserAgent { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? RequestMethod { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? RequestPath { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Payload { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Result { get; set; }

    public bool IsSuccess { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
