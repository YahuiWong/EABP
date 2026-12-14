using System.Collections.Concurrent;
using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.DbMigrator.Services;
using E.ABP.Framework.EventBus;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace E.ABP.Framework.DbMigrator.Handlers;

public class TenantDbMigrationRequestedEventHandler :
    IDistributedEventHandler<TenantDbMigrationRequestedEto>,
    ILocalEventHandler<TenantDbMigrationRequestedEto>,
    ITransientDependency
{
    private static readonly ConcurrentDictionary<Guid, DateTimeOffset> ProcessedRequestIds = new();
    private static readonly TimeSpan ProcessedRequestTtl = TimeSpan.FromMinutes(10);

    private readonly ITenantDbMigrationOrchestrator _orchestrator;
    private readonly IEabpEventPublisher _eventPublisher;
    private readonly ILogger<TenantDbMigrationRequestedEventHandler> _logger;

    public TenantDbMigrationRequestedEventHandler(
        ITenantDbMigrationOrchestrator orchestrator,
        IEabpEventPublisher eventPublisher,
        ILogger<TenantDbMigrationRequestedEventHandler> logger)
    {
        _orchestrator = orchestrator;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task HandleEventAsync(TenantDbMigrationRequestedEto eventData)
    {
        if (!TryMarkRequest(eventData.RequestId))
        {
            _logger.LogWarning(
                "Duplicate tenant db migration request ignored. requestId={RequestId}, tenantId={TenantId}, service={ServiceName}",
                eventData.RequestId,
                eventData.TenantId,
                eventData.ServiceName);
            return;
        }

        try
        {
            var result = await _orchestrator.ExecuteAsync(eventData);
            if (result.Skipped)
            {
                return;
            }

            await _eventPublisher.PublishAsync(new TenantDbMigrationCompletedEto
            {
                RequestId = eventData.RequestId,
                TenantId = eventData.TenantId,
                ServiceName = eventData.ServiceName,
                AppliedScriptCount = result.AppliedScriptCount,
                AppliedSeedCount = result.AppliedSeedCount,
                CurrentVersion = result.CurrentVersion,
                CompletedAt = DateTimeOffset.UtcNow
            }, onUnitOfWorkComplete: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Tenant db migration request failed. requestId={RequestId}, tenantId={TenantId}, service={ServiceName}",
                eventData.RequestId,
                eventData.TenantId,
                eventData.ServiceName);

            await _eventPublisher.PublishAsync(new TenantDbMigrationFailedEto
            {
                RequestId = eventData.RequestId,
                TenantId = eventData.TenantId,
                ServiceName = eventData.ServiceName,
                ErrorMessage = ex.Message,
                FailedAt = DateTimeOffset.UtcNow
            }, onUnitOfWorkComplete: false);
        }
    }

    private static bool TryMarkRequest(Guid requestId)
    {
        CleanupExpiredMarks();
        return ProcessedRequestIds.TryAdd(requestId, DateTimeOffset.UtcNow);
    }

    private static void CleanupExpiredMarks()
    {
        if (ProcessedRequestIds.IsEmpty)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var item in ProcessedRequestIds)
        {
            if (now - item.Value > ProcessedRequestTtl)
            {
                ProcessedRequestIds.TryRemove(item.Key, out _);
            }
        }
    }
}
