using E.ABP.Modules.BpmManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.BpmManagement.Application.Contracts.IServices;

public interface IBpmManagementService : IApplicationService, IRemoteService
{
    Task<BpmProcessDefinitionDto> UpsertAsync(UpsertBpmProcessDefinitionInput input);

    Task<IReadOnlyList<BpmProcessDefinitionDto>> GetListAsync();

    Task DeleteAsync(string key);
}
