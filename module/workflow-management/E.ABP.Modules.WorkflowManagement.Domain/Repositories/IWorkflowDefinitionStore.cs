using E.ABP.Modules.WorkflowManagement.Domain.Models;

namespace E.ABP.Modules.WorkflowManagement.Domain.Repositories;

public interface IWorkflowDefinitionStore
{
    Task UpsertAsync(WorkflowDefinition entity);

    Task<WorkflowDefinition?> FindAsync(string key);

    Task<IReadOnlyList<WorkflowDefinition>> GetListAsync();

    Task DeleteAsync(string key);
}
