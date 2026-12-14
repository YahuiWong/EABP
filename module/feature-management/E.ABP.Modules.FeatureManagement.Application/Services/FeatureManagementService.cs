using E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;
using E.ABP.Modules.FeatureManagement.Application.Contracts.IServices;
using E.ABP.Modules.FeatureManagement.Domain.Models;
using E.ABP.Modules.FeatureManagement.Domain.Providers;
using E.ABP.Modules.FeatureManagement.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.FeatureManagement.Application.Services;

public class FeatureManagementService : ApplicationService, IFeatureManagementService
{
    private readonly IFeatureDefinitionProvider _definitionProvider;
    private readonly IFeatureDefinitionStore _definitionStore;
    private readonly IFeatureValueStore _featureValueStore;

    public FeatureManagementService(
        IFeatureDefinitionProvider definitionProvider,
        IFeatureDefinitionStore definitionStore,
        IFeatureValueStore featureValueStore)
    {
        _definitionProvider = definitionProvider;
        _definitionStore = definitionStore;
        _featureValueStore = featureValueStore;
    }

    [HttpGet]
    [Route("feature-management/definitions/page")]
    public async Task<PagedResultDto<FeatureDefinitionDto>> GetDefinitionPageAsync(FeatureDefinitionGetListInputVo input)
    {
        await EnsureDefaultDefinitionsAsync();
        var skipCount = NormalizeSkipCount(input.SkipCount, input.MaxResultCount);
        var total = await _definitionStore.GetCountAsync(input.Key, input.Name);
        var items = await _definitionStore.GetListAsync(input.Key, input.Name, skipCount, input.MaxResultCount);

        return new PagedResultDto<FeatureDefinitionDto>(
            total,
            items.Select(MapDefinition).ToList()
        );
    }

    [HttpGet]
    [Route("feature-management/definitions")]
    public async Task<List<FeatureDefinitionDto>> GetDefinitionsAsync()
    {
        await EnsureDefaultDefinitionsAsync();
        var definitions = await _definitionStore.GetAllAsync();
        return definitions.Select(MapDefinition).ToList();
    }

    [HttpGet]
    [Route("feature-management/definitions/{id}")]
    public async Task<FeatureDefinitionDto?> GetDefinitionAsync(Guid id)
    {
        await EnsureDefaultDefinitionsAsync();
        var entity = await _definitionStore.FindByIdAsync(id);
        return entity is null ? null : MapDefinition(entity);
    }

    [HttpPost]
    [Route("feature-management/definitions")]
    public async Task<FeatureDefinitionDto> CreateDefinitionAsync(FeatureDefinitionCreateInputVo input)
    {
        EnsureDefinitionInputIsValid(input.Key, input.Name, input.DefaultValue);
        await EnsureDefaultDefinitionsAsync();
        await EnsureKeyNotExistsAsync(input.Key);

        var entity = new FeatureDefinition
        {
            Id = Guid.NewGuid(),
            Key = input.Key.Trim(),
            Name = input.Name.Trim(),
            Description = NormalizeDescription(input.Description),
            DefaultValue = input.DefaultValue.Trim(),
            CreationTime = DateTime.UtcNow
        };

        var created = await _definitionStore.InsertAsync(entity);
        return MapDefinition(created);
    }

    [HttpPut]
    [Route("feature-management/definitions/{id}")]
    public async Task<FeatureDefinitionDto> UpdateDefinitionAsync(Guid id, FeatureDefinitionUpdateInputVo input)
    {
        EnsureDefinitionInputIsValid(input.Key, input.Name, input.DefaultValue);
        await EnsureDefaultDefinitionsAsync();

        var entity = await _definitionStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Feature definition not found: {id}");
        }

        var sameKeyEntity = await _definitionStore.FindByKeyAsync(input.Key);
        if (sameKeyEntity is not null && sameKeyEntity.Id != id)
        {
            throw new UserFriendlyException($"Feature key already exists: {input.Key}");
        }

        entity.Key = input.Key.Trim();
        entity.Name = input.Name.Trim();
        entity.Description = NormalizeDescription(input.Description);
        entity.DefaultValue = input.DefaultValue.Trim();
        entity.LastModificationTime = DateTime.UtcNow;

        var updated = await _definitionStore.UpdateAsync(entity);
        return MapDefinition(updated);
    }

    [HttpDelete]
    [Route("feature-management/definitions/{id}")]
    public async Task DeleteDefinitionAsync(Guid id)
    {
        await EnsureDefaultDefinitionsAsync();
        var entity = await _definitionStore.FindByIdAsync(id);
        if (entity is null)
        {
            return;
        }

        await _definitionStore.DeleteAsync(id);
        await _featureValueStore.RemoveAllAsync(entity.Key);
    }

    [HttpGet]
    [Route("feature-management/values/{tenantId?}")]
    public async Task<List<FeatureValueDto>> GetValuesAsync(Guid? tenantId = null)
    {
        await EnsureDefaultDefinitionsAsync();
        var normalizedTenantId = NormalizeTenantId(tenantId);
        var definitions = await _definitionStore.GetAllAsync();
        var overriddenValues = await _featureValueStore.GetAllAsync(normalizedTenantId);
        var result = new List<FeatureValueDto>(definitions.Count);

        foreach (var definition in definitions)
        {
            var isOverridden = overriddenValues.TryGetValue(definition.Key, out var value);
            result.Add(new FeatureValueDto
            {
                Key = definition.Key,
                Value = isOverridden ? value! : definition.DefaultValue,
                IsOverridden = isOverridden,
                TenantId = normalizedTenantId
            });
        }

        return result;
    }

    [HttpGet]
    [Route("feature-management/value/{tenantId?}")]
    public async Task<FeatureValueDto> GetValueAsync(string key, Guid? tenantId = null)
    {
        var normalizedTenantId = NormalizeTenantId(tenantId);
        var definition = await FindDefinitionOrThrowAsync(key);
        var value = await _featureValueStore.GetAsync(definition.Key, normalizedTenantId);

        return new FeatureValueDto
        {
            Key = definition.Key,
            Value = value ?? definition.DefaultValue,
            IsOverridden = value is not null,
            TenantId = normalizedTenantId
        };
    }

    [HttpPost]
    [Route("feature-management/set-value")]
    public async Task SetValueAsync(SetFeatureValueInput input)
    {
        var normalizedTenantId = NormalizeTenantId(input.TenantId);
        var definition = await FindDefinitionOrThrowAsync(input.Key);
        var normalizedInputValue = input.Value.Trim();

        if (string.Equals(definition.DefaultValue, normalizedInputValue, StringComparison.Ordinal))
        {
            await _featureValueStore.RemoveAsync(definition.Key, normalizedTenantId);
            return;
        }

        await _featureValueStore.SetAsync(definition.Key, normalizedInputValue, normalizedTenantId);
    }

    [HttpPost]
    [Route("feature-management/is-enabled/{tenantId?}")]
    public async Task<bool> IsEnabledAsync(string key, Guid? tenantId = null)
    {
        var value = await GetValueAsync(key, tenantId);
        return IsTruthy(value.Value);
    }

    private async Task<FeatureDefinition> FindDefinitionOrThrowAsync(string key)
    {
        await EnsureDefaultDefinitionsAsync();
        var definition = await _definitionStore.FindByKeyAsync(key);
        if (definition is null)
        {
            throw new UserFriendlyException($"Feature definition not found: {key}");
        }

        return definition;
    }

    private async Task EnsureKeyNotExistsAsync(string key)
    {
        if (await _definitionStore.FindByKeyAsync(key) is not null)
        {
            throw new UserFriendlyException($"Feature key already exists: {key}");
        }
    }

    private async Task EnsureDefaultDefinitionsAsync()
    {
        var defaults = _definitionProvider.GetDefinitions();
        foreach (var definition in defaults)
        {
            if (await _definitionStore.FindByKeyAsync(definition.Key) is not null)
            {
                continue;
            }

            await _definitionStore.InsertAsync(new FeatureDefinition
            {
                Id = Guid.NewGuid(),
                Key = definition.Key,
                Name = definition.Name,
                Description = definition.Description,
                DefaultValue = definition.DefaultValue,
                CreationTime = DateTime.UtcNow
            });
        }
    }

    private static void EnsureDefinitionInputIsValid(string key, string name, string defaultValue)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new UserFriendlyException("Feature key cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new UserFriendlyException("Feature name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(defaultValue))
        {
            throw new UserFriendlyException("Feature default value cannot be empty.");
        }
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    private static int NormalizeSkipCount(int skipCount, int maxResultCount)
    {
        if (skipCount <= 1)
        {
            return 0;
        }

        var pageSize = maxResultCount <= 0 ? 10 : maxResultCount;
        return (skipCount - 1) * pageSize;
    }

    private static Guid? NormalizeTenantId(Guid? tenantId)
    {
        return tenantId == Guid.Empty ? null : tenantId;
    }

    private static FeatureDefinitionDto MapDefinition(FeatureDefinition entity)
    {
        return new FeatureDefinitionDto
        {
            Id = entity.Id,
            Key = entity.Key,
            Name = entity.Name,
            Description = entity.Description,
            DefaultValue = entity.DefaultValue
        };
    }

    private static bool IsTruthy(string value)
    {
        if (bool.TryParse(value, out var boolValue))
        {
            return boolValue;
        }

        return value == "1";
    }
}
