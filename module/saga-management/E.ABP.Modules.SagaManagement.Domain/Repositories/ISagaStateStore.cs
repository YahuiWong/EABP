using E.ABP.Modules.SagaManagement.Domain.Models;

namespace E.ABP.Modules.SagaManagement.Domain.Repositories;

public interface ISagaStateStore
{
    Task<SagaInstance?> FindAsync(Guid sagaId, CancellationToken cancellationToken = default);

    Task UpsertAsync(SagaInstance instance, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SagaInstance>> GetLatestAsync(int maxResultCount = 20, CancellationToken cancellationToken = default);
}
