using E.ABP.Modules.ReportManagement.Application.Contracts.Dtos;
using E.ABP.Modules.ReportManagement.Application.Contracts.IServices;
using E.ABP.Modules.ReportManagement.Domain.Models;
using E.ABP.Modules.ReportManagement.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.ReportManagement.Application.Services;

public class ReportManagementService : ApplicationService, IReportManagementService
{
    private readonly IReportDefinitionStore _store;

    public ReportManagementService(IReportDefinitionStore store)
    {
        _store = store;
    }

    [HttpPost]
    [Route("report-management/upsert")]
    public async Task<ReportDefinitionDto> UpsertAsync(UpsertReportDefinitionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Key))
        {
            throw new UserFriendlyException("Key cannot be empty.");
        }

        var entity = await _store.FindAsync(input.Key) ?? new ReportDefinition
        {
            Id = Guid.NewGuid(),
            Key = input.Key
        };

        entity.Name = input.Name;
        entity.Description = input.Description;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _store.UpsertAsync(entity);

        return new ReportDefinitionDto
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
    [Route("report-management")]
    public async Task<IReadOnlyList<ReportDefinitionDto>> GetListAsync()
    {
        var entities = await _store.GetListAsync();
        return entities.Select(x => new ReportDefinitionDto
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
    [Route("report-management")]
    public Task DeleteAsync(string key)
    {
        return _store.DeleteAsync(key);
    }
}
