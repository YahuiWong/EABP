using E.ABP.Modules.AuditLogging.Domain.Models;

namespace E.ABP.Modules.AuditLogging.Domain.Repositories;

public interface IAuditEventStore
{
    Task AppendAsync(AuditEvent auditEvent);

    Task<(int TotalCount, IReadOnlyList<AuditEvent> Items)> QueryAsync(AuditEventQuery query);
}
