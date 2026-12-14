using E.ABP.Modules.SagaManagement.Domain.Shared.Events;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public interface ISagaEventPublisher
{
    Task PublishOrderCreatedAsync(SagaOrderCreatedEto eventData, CancellationToken cancellationToken = default);

    Task PublishInventoryReleaseAsync(SagaInventoryReleaseRequestedEto eventData, CancellationToken cancellationToken = default);
}
