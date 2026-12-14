using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.AuditLogging.Domain.Models;
using E.ABP.Modules.AuditLogging.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.AuditLogging.SqlSugarCore.Stores;

public class SqlSugarAuditEventStore : IAuditEventStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarAuditEventStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AppendAsync(AuditEvent auditEvent)
    {
        Normalize(auditEvent);
        await _dbContext.SqlSugarClient.Insertable(auditEvent).ExecuteCommandAsync();
    }

    public async Task<(int TotalCount, IReadOnlyList<AuditEvent> Items)> QueryAsync(AuditEventQuery query)
    {
        var safeSkipCount = Math.Max(query.SkipCount, 0);
        var safeMaxResultCount = query.MaxResultCount <= 0 ? 20 : query.MaxResultCount;

        var baseQuery = _dbContext.SqlSugarClient.Queryable<AuditEvent>()
            .WhereIF(query.EventType.HasValue, x => x.EventType == query.EventType!.Value)
            .WhereIF(!string.IsNullOrWhiteSpace(query.UserName), x => x.UserName == query.UserName)
            .WhereIF(!string.IsNullOrWhiteSpace(query.ClientIp), x => x.ClientIp == query.ClientIp)
            .WhereIF(query.TenantId.HasValue, x => x.TenantId == query.TenantId!.Value)
            .WhereIF(query.StartTime.HasValue, x => x.CreationTime >= query.StartTime!.Value)
            .WhereIF(query.EndTime.HasValue, x => x.CreationTime <= query.EndTime!.Value);

        var totalCount = await baseQuery.CountAsync();
        var items = await baseQuery
            .OrderBy(x => x.CreationTime, OrderByType.Desc)
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToListAsync();
        return (totalCount, items);
    }

    private static void Normalize(AuditEvent auditEvent)
    {
        auditEvent.Action = auditEvent.Action.Trim();
        auditEvent.UserName = string.IsNullOrWhiteSpace(auditEvent.UserName) ? null : auditEvent.UserName.Trim();
        auditEvent.ClientIp = string.IsNullOrWhiteSpace(auditEvent.ClientIp) ? null : auditEvent.ClientIp.Trim();
        auditEvent.ClientLocation = string.IsNullOrWhiteSpace(auditEvent.ClientLocation) ? null : auditEvent.ClientLocation.Trim();
        auditEvent.UserAgent = string.IsNullOrWhiteSpace(auditEvent.UserAgent) ? null : auditEvent.UserAgent.Trim();
        auditEvent.RequestMethod = string.IsNullOrWhiteSpace(auditEvent.RequestMethod) ? null : auditEvent.RequestMethod.Trim();
        auditEvent.RequestPath = string.IsNullOrWhiteSpace(auditEvent.RequestPath) ? null : auditEvent.RequestPath.Trim();
        auditEvent.Payload = string.IsNullOrWhiteSpace(auditEvent.Payload) ? null : auditEvent.Payload.Trim();
        auditEvent.Result = string.IsNullOrWhiteSpace(auditEvent.Result) ? null : auditEvent.Result.Trim();
        auditEvent.CreationTime = auditEvent.CreationTime == default ? DateTime.UtcNow : auditEvent.CreationTime;
    }
}
