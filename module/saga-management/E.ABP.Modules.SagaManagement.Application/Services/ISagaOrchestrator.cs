using E.ABP.Modules.SagaManagement.Domain.Shared.Events;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public interface ISagaOrchestrator
{
    Task HandleInventoryReservedAsync(SagaInventoryReservedEto eventData, CancellationToken cancellationToken = default);

    Task HandleInventoryRejectedAsync(SagaInventoryRejectedEto eventData, CancellationToken cancellationToken = default);

    Task HandleInventoryCompensatedAsync(SagaInventoryCompensatedEto eventData, CancellationToken cancellationToken = default);
}
