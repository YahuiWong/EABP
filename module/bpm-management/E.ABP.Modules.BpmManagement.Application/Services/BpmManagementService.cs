using E.ABP.Modules.BpmManagement.Application.Contracts.Dtos;
using E.ABP.Modules.BpmManagement.Application.Contracts.IServices;
using E.ABP.Modules.BpmManagement.Domain.Models;
using E.ABP.Modules.BpmManagement.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.BpmManagement.Application.Services;

public class BpmManagementService : ApplicationService, IBpmManagementService
{
    private readonly IBpmProcessDefinitionStore _store;

    public BpmManagementService(IBpmProcessDefinitionStore store)
    {
        _store = store;
    }

    [HttpPost]
    [Route("bpm-management/upsert")]
    public async Task<BpmProcessDefinitionDto> UpsertAsync(UpsertBpmProcessDefinitionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Key))
        {
            throw new UserFriendlyException("Key cannot be empty.");
        }

        var entity = await _store.FindAsync(input.Key) ?? new BpmProcessDefinition
        {
            Id = Guid.NewGuid(),
            Key = input.Key
        };

        entity.Name = input.Name;
        entity.Description = input.Description;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _store.UpsertAsync(entity);

        return new BpmProcessDefinitionDto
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
    [Route("bpm-management")]
    public async Task<IReadOnlyList<BpmProcessDefinitionDto>> GetListAsync()
    {
        var entities = await _store.GetListAsync();
        return entities.Select(x => new BpmProcessDefinitionDto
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
    [Route("bpm-management")]
    public Task DeleteAsync(string key)
    {
        return _store.DeleteAsync(key);
    }
}
