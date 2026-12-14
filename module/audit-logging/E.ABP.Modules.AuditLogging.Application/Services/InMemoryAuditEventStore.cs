using System.Collections.Concurrent;
using E.ABP.Modules.AuditLogging.Domain.Models;
using E.ABP.Modules.AuditLogging.Domain.Repositories;

namespace E.ABP.Modules.AuditLogging.Application.Services;

public class InMemoryAuditEventStore : IAuditEventStore
{
    private readonly ConcurrentQueue<AuditEvent> _events = new();

    public Task AppendAsync(AuditEvent auditEvent)
    {
        _events.Enqueue(auditEvent);
        return Task.CompletedTask;
    }

    public Task<(int TotalCount, IReadOnlyList<AuditEvent> Items)> QueryAsync(AuditEventQuery query)
    {
        var filtered = _events.Where(x =>
                (!query.EventType.HasValue || x.EventType == query.EventType.Value) &&
                (string.IsNullOrWhiteSpace(query.UserName) || x.UserName == query.UserName) &&
                (string.IsNullOrWhiteSpace(query.ClientIp) || x.ClientIp == query.ClientIp) &&
                (!query.TenantId.HasValue || x.TenantId == query.TenantId) &&
                (!query.StartTime.HasValue || x.CreationTime >= query.StartTime.Value) &&
                (!query.EndTime.HasValue || x.CreationTime <= query.EndTime.Value))
            .OrderByDescending(x => x.CreationTime);

        var totalCount = filtered.Count();
        var items = filtered.Skip(query.SkipCount).Take(query.MaxResultCount).ToList();
        return Task.FromResult((totalCount, (IReadOnlyList<AuditEvent>)items));
    }
}
