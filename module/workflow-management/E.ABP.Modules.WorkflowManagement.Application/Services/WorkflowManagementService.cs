using E.ABP.Modules.WorkflowManagement.Application.Contracts.Dtos;
using E.ABP.Modules.WorkflowManagement.Application.Contracts.IServices;
using E.ABP.Modules.WorkflowManagement.Domain.Models;
using E.ABP.Modules.WorkflowManagement.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.WorkflowManagement.Application.Services;

public class WorkflowManagementService : ApplicationService, IWorkflowManagementService
{
    private readonly IWorkflowDefinitionStore _store;

    public WorkflowManagementService(IWorkflowDefinitionStore store)
    {
        _store = store;
    }

    [HttpPost]
    [Route("workflow-management/upsert")]
    public async Task<WorkflowDefinitionDto> UpsertAsync(UpsertWorkflowDefinitionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Key))
        {
            throw new UserFriendlyException("Key cannot be empty.");
        }

        var entity = await _store.FindAsync(input.Key) ?? new WorkflowDefinition
        {
            Id = Guid.NewGuid(),
            Key = input.Key
        };

        entity.Name = input.Name;
        entity.Description = input.Description;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _store.UpsertAsync(entity);

        return new WorkflowDefinitionDto
        {
            Id = entity.Id,
            Key = entity.Key,
            Name = entity.Name,
            Description = entity.Description,
            IsEnabled = entity.IsEnabled,
            LastModificationTime = entity.LastModificationTime
        };
    }

    [HttpGet]
    [Route("workflow-management")]
    public async Task<IReadOnlyList<WorkflowDefinitionDto>> GetListAsync()
    {
        var entities = await _store.GetListAsync();
        return entities.Select(x => new WorkflowDefinitionDto
        {
            Id = x.Id,
            Key = x.Key,
            Name = x.Name,
            Description = x.Description,
            IsEnabled = x.IsEnabled,
            LastModificationTime = x.LastModificationTime
        }).ToList();
    }

    [HttpDelete]
    [Route("workflow-management")]
    public Task DeleteAsync(string key)
    {
        return _store.DeleteAsync(key);
    }
}
