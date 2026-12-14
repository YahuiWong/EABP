using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Modules.TenantManagement.Domain.Shared.Constants;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace E.ABP.Modules.TenantManagement.Application.Services;

public class TenantDbMigrationSyncEventHandler :
    ILocalEventHandler<TenantDbMigrationProgressEto>,
    IDistributedEventHandler<TenantDbMigrationProgressEto>,
    ILocalEventHandler<TenantDbMigrationCompletedEto>,
    IDistributedEventHandler<TenantDbMigrationCompletedEto>,
    ILocalEventHandler<TenantDbMigrationFailedEto>,
    IDistributedEventHandler<TenantDbMigrationFailedEto>,
    ITransientDependency
{
    private const int MaxTextLength = 255;

    private readonly ITenantDbMigrationSyncRecordStore _recordStore;

    public TenantDbMigrationSyncEventHandler(ITenantDbMigrationSyncRecordStore recordStore)
    {
        _recordStore = recordStore;
    }

    public async Task HandleEventAsync(TenantDbMigrationProgressEto eventData)
    {
        if (eventData.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(eventData.ServiceName))
        {
            return;
        }

        var record = await _recordStore.FindByRequestAndServiceAsync(eventData.RequestId, eventData.ServiceName);
        if (record is null || IsFinalState(record.Status))
        {
            return;
        }

        record.Status = TenantDbMigrationSyncStatus.Running;
        record.StartedAt ??= eventData.OccurredAt.UtcDateTime;
        record.LastStage = Truncate(eventData.Stage);
        record.LastMessage = Truncate(eventData.Message);
        record.LastModificationTime = DateTime.UtcNow;

        await _recordStore.UpdateAsync(record);
    }

    public async Task HandleEventAsync(TenantDbMigrationCompletedEto eventData)
    {
        if (eventData.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(eventData.ServiceName))
        {
            return;
        }

        var record = await _recordStore.FindByRequestAndServiceAsync(eventData.RequestId, eventData.ServiceName);
        if (record is null)
        {
            return;
        }

        record.Status = TenantDbMigrationSyncStatus.Succeeded;
        record.StartedAt ??= eventData.CompletedAt.UtcDateTime;
        record.CompletedAt = eventData.CompletedAt.UtcDateTime;
        record.CurrentVersion = string.IsNullOrWhiteSpace(eventData.CurrentVersion)
            ? (record.TargetVersion ?? record.CurrentVersion)
            : eventData.CurrentVersion;
        record.LastStage = "Completed";
        record.LastMessage = Truncate($"Applied scripts: {eventData.AppliedScriptCount}, seeds: {eventData.AppliedSeedCount}.");
        record.LastError = null;
        record.LastModificationTime = DateTime.UtcNow;

        await _recordStore.UpdateAsync(record);
    }

    public async Task HandleEventAsync(TenantDbMigrationFailedEto eventData)
    {
        if (eventData.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(eventData.ServiceName))
        {
            return;
        }

        var record = await _recordStore.FindByRequestAndServiceAsync(eventData.RequestId, eventData.ServiceName);
        if (record is null || string.Equals(record.Status, TenantDbMigrationSyncStatus.Succeeded, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        record.Status = TenantDbMigrationSyncStatus.Failed;
        record.StartedAt ??= eventData.FailedAt.UtcDateTime;
        record.CompletedAt = eventData.FailedAt.UtcDateTime;
        record.LastStage = "Failed";
        record.LastError = Truncate(eventData.ErrorMessage);
        record.LastMessage = Truncate(eventData.ErrorMessage);
        record.LastModificationTime = DateTime.UtcNow;

        await _recordStore.UpdateAsync(record);
    }

    private static bool IsFinalState(string status)
    {
        return string.Equals(status, TenantDbMigrationSyncStatus.Succeeded, StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, TenantDbMigrationSyncStatus.Failed, StringComparison.OrdinalIgnoreCase);
    }

    private static string? Truncate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return value.Length <= MaxTextLength
            ? value
            : value[..MaxTextLength];
    }
}
