using E.ABP.Modules.WorkflowManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.WorkflowManagement.Application.Contracts.IServices;

public interface IWorkflowManagementService : IApplicationService, IRemoteService
{
    Task<WorkflowDefinitionDto> UpsertAsync(UpsertWorkflowDefinitionInput input);

    Task<IReadOnlyList<WorkflowDefinitionDto>> GetListAsync();

    Task DeleteAsync(string key);
}
