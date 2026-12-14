using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.Domain.Repositories;
using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using Microsoft.Extensions.Logging;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public class SagaOrchestrator : ISagaOrchestrator
{
    private readonly ISagaStateStore _stateStore;
    private readonly ISagaEventPublisher _eventPublisher;
    private readonly ILogger<SagaOrchestrator> _logger;

    public SagaOrchestrator(
        ISagaStateStore stateStore,
        ISagaEventPublisher eventPublisher,
        ILogger<SagaOrchestrator> logger)
    {
        _stateStore = stateStore;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task HandleInventoryReservedAsync(SagaInventoryReservedEto eventData, CancellationToken cancellationToken = default)
    {
        var state = await _stateStore.FindAsync(eventData.SagaId, cancellationToken);
        if (state is null)
        {
            _logger.LogWarning("Saga state not found when handling inventory reserved. SagaId={SagaId}", eventData.SagaId);
            return;
        }

        if (state.Status is SagaLifecycleStatus.Completed or SagaLifecycleStatus.Compensated)
        {
            state.AddStep("InventoryReservedIgnored", "Duplicate event ignored.");
            await _stateStore.UpsertAsync(state, cancellationToken);
            return;
        }

        state.Status = SagaLifecycleStatus.Completed;
        state.AddStep("InventoryReserved", $"Inventory reserved successfully. ReservationId={eventData.ReservationId}");

        await _stateStore.UpsertAsync(state, cancellationToken);
    }

    public async Task HandleInventoryRejectedAsync(SagaInventoryRejectedEto eventData, CancellationToken cancellationToken = default)
    {
        var state = await _stateStore.FindAsync(eventData.SagaId, cancellationToken);
        if (state is null)
        {
            _logger.LogWarning("Saga state not found when handling inventory rejected. SagaId={SagaId}", eventData.SagaId);
            return;
        }

        if (state.Status is SagaLifecycleStatus.Compensating or SagaLifecycleStatus.Compensated)
        {
            state.AddStep("InventoryRejectedIgnored", "Duplicate reject event ignored.");
            await _stateStore.UpsertAsync(state, cancellationToken);
            return;
        }

        state.Status = SagaLifecycleStatus.Compensating;
        state.AddStep("InventoryRejected", $"Inventory reject reason: {eventData.Reason}");

        var compensation = new SagaInventoryReleaseRequestedEto
        {
            SagaId = eventData.SagaId,
            OrderNumber = eventData.OrderNumber,
            Reason = eventData.Reason,
            CreationTime = DateTime.UtcNow
        };

        await _eventPublisher.PublishInventoryReleaseAsync(compensation, cancellationToken);

        state.AddStep("CompensationRequested", "Inventory release event has been published.");
        await _stateStore.UpsertAsync(state, cancellationToken);
    }

    public async Task HandleInventoryCompensatedAsync(SagaInventoryCompensatedEto eventData, CancellationToken cancellationToken = default)
    {
        var state = await _stateStore.FindAsync(eventData.SagaId, cancellationToken);
        if (state is null)
        {
            _logger.LogWarning("Saga state not found when handling inventory compensated. SagaId={SagaId}", eventData.SagaId);
            return;
        }

        state.Status = SagaLifecycleStatus.Compensated;
        state.AddStep("InventoryCompensated", $"Compensation completed. ReferenceId={eventData.ReferenceId}");

        await _stateStore.UpsertAsync(state, cancellationToken);
    }
}
