using E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SagaManagement.Application.Contracts.IServices;

public interface ISagaDemoService : IApplicationService, IRemoteService
{
    Task<SagaStateDto> StartAsync(StartSagaInput input);

    Task<SagaStateDto?> GetAsync(Guid sagaId);

    Task<IReadOnlyList<SagaStateDto>> GetLatestAsync(int maxResultCount = 20);
}
