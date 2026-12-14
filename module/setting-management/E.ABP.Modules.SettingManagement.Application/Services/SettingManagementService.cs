using System.Text.Json;
using E.ABP.Framework.EventBus;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using E.ABP.Modules.SettingManagement.Domain.Shared.Events;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SettingManagement.Application.Services;

public class SettingManagementService : ApplicationService, ISettingManagementService
{
    private const string SensitiveMask = "******";

    private readonly ISettingStore _settingStore;
    private readonly ISettingGroupStore _settingGroupStore;
    private readonly ISettingValueEncryptionService _encryptionService;
    private readonly IDistributedCache _distributedCache;
    private readonly ISettingCacheVersionProvider _cacheVersionProvider;
    private readonly IEabpEventPublisher _eventPublisher;
    private readonly IConfiguration _configuration;

    public SettingManagementService(
        ISettingStore settingStore,
        ISettingGroupStore settingGroupStore,
        ISettingValueEncryptionService encryptionService,
        IDistributedCache distributedCache,
        ISettingCacheVersionProvider cacheVersionProvider,
        IEabpEventPublisher eventPublisher,
        IConfiguration configuration)
    {
        _settingStore = settingStore;
        _settingGroupStore = settingGroupStore;
        _encryptionService = encryptionService;
        _distributedCache = distributedCache;
        _cacheVersionProvider = cacheVersionProvider;
        _eventPublisher = eventPublisher;
        _configuration = configuration;
    }

    [HttpGet]
    [Route("setting-management/group-list")]
    public async Task<IReadOnlyList<SettingGroupGetOutputDto>> GetGroupListAsync()
    {
        var groups = await _settingGroupStore.GetListAsync();
        return groups.Select(MapToGroupOutput).ToList();
    }

    [HttpGet]
    [Route("setting-management/tabs")]
    public async Task<IReadOnlyList<SettingGroupTabOutputDto>> GetGroupTabsAsync()
    {
        var groups = await _settingGroupStore.GetListAsync();
        var tabs = new List<SettingGroupTabOutputDto>(groups.Count);
        foreach (var group in groups)
        {
            var count = await _settingStore.GetDefinitionCountByGroupIdAsync(group.Id);
            tabs.Add(new SettingGroupTabOutputDto
            {
                Id = group.Id,
                GroupName = group.GroupName,
                GroupKey = group.GroupKey,
                Description = group.Description,
                Sort = group.Sort,
                DefinitionCount = count
            });
        }

        return tabs;
    }

    [HttpPost]
    [Route("setting-management/group")]
    public async Task<SettingGroupGetOutputDto> CreateGroupAsync(SettingGroupCreateInputVo input)
    {
        EnsureGroupInputIsValid(input.GroupName, input.GroupKey);
        await EnsureGroupKeyNotExistsAsync(input.GroupKey);

        var entity = new SettingGroup
        {
            Id = Guid.NewGuid(),
            GroupName = input.GroupName.Trim(),
            GroupKey = input.GroupKey.Trim(),
            Description = NormalizeOptionalText(input.Description),
            Sort = input.Sort,
            CreationTime = DateTime.UtcNow
        };

        var saved = await _settingGroupStore.InsertAsync(entity);
        await NotifySettingChangedAsync(saved.Id, null);
        return MapToGroupOutput(saved);
    }

    [HttpPut]
    [Route("setting-management/group/{id}")]
    public async Task<SettingGroupGetOutputDto> UpdateGroupAsync(Guid id, SettingGroupUpdateInputVo input)
    {
        EnsureGroupInputIsValid(input.GroupName, input.GroupKey);
        var entity = await _settingGroupStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Setting group not found: {id}");
        }

        var sameKeyEntity = await _settingGroupStore.FindByKeyAsync(input.GroupKey);
        if (sameKeyEntity is not null && sameKeyEntity.Id != id)
        {
            throw new UserFriendlyException($"Setting group key already exists: {input.GroupKey}");
        }

        entity.GroupName = input.GroupName.Trim();
        entity.GroupKey = input.GroupKey.Trim();
        entity.Description = NormalizeOptionalText(input.Description);
        entity.Sort = input.Sort;
        entity.LastModificationTime = DateTime.UtcNow;

        var saved = await _settingGroupStore.UpdateAsync(entity);
        await NotifySettingChangedAsync(saved.Id, null);
        return MapToGroupOutput(saved);
    }

    [HttpDelete]
    [Route("setting-management/group/{id}")]
    public async Task DeleteGroupAsync(Guid id)
    {
        var count = await _settingStore.GetCountByGroupIdAsync(id);
        if (count > 0)
        {
            throw new UserFriendlyException("Setting group is in use by settings.");
        }

        await _settingGroupStore.DeleteAsync(id);
        await NotifySettingChangedAsync(id, null);
    }

    [HttpGet]
    [Route("setting-management/group/{groupId}/items")]
    public async Task<SettingGroupResolvedOutputDto> GetGroupSettingsAsync(Guid groupId, SettingGroupResolveInputVo input)
    {
        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        var group = await _settingGroupStore.FindByIdAsync(groupId);
        if (group is null)
        {
            throw new UserFriendlyException($"Setting group not found: {groupId}");
        }

        var normalizedScopeKey = NormalizeScopeKey(input.Scope, input.ScopeKey);
        var cacheable = string.IsNullOrWhiteSpace(input.Keyword);

        if (cacheable)
        {
            var version = await _cacheVersionProvider.GetVersionAsync();
            var cacheKey = BuildGroupSettingsCacheKey(groupId, input, version);
            var cachedPayload = await _distributedCache.GetStringAsync(cacheKey);
            if (!string.IsNullOrWhiteSpace(cachedPayload))
            {
                var cached = JsonSerializer.Deserialize<SettingGroupResolvedOutputDto>(cachedPayload);
                if (cached is not null)
                {
                    return cached;
                }
            }
        }

        var definitions = await _settingStore.GetListAsync(
            input.Keyword,
            input.Keyword,
            groupId,
            SettingScope.Global,
            null,
            0,
            int.MaxValue);

        var sortedDefinitions = definitions
            .OrderBy(x => x.OrderNum)
            .ThenBy(x => x.SettingKey)
            .ToList();

        var items = new List<SettingResolvedItemOutputDto>(sortedDefinitions.Count);
        foreach (var definition in sortedDefinitions)
        {
            var currentRecord = await ResolveCurrentRecordAsync(definition, input.Scope, normalizedScopeKey);
            var (effectiveValue, source) = await ResolveEffectiveValueAsync(
                definition,
                input.Scope,
                normalizedScopeKey,
                input.TenantScopeKey,
                input.IncludeSensitive);

            var isValueMasked = definition.IsSensitive && !input.IncludeSensitive;
            var currentValue = currentRecord is null
                ? null
                : ReadValue(currentRecord, includeSensitive: input.IncludeSensitive, maskWhenHidden: true);

            if (isValueMasked)
            {
                currentValue = currentRecord is null ? null : string.Empty;
            }

            var item = new SettingResolvedItemOutputDto
            {
                DefinitionId = definition.Id,
                SettingName = definition.SettingName,
                SettingKey = definition.SettingKey,
                SettingType = definition.SettingType,
                DisplayName = definition.DisplayName,
                Description = definition.Description,
                DefaultValue = isValueMasked ? SensitiveMask : definition.DefaultValue,
                EffectiveValue = effectiveValue,
                CurrentValue = currentValue,
                ValueSource = source,
                HasOverride = HasOverride(currentRecord, input.Scope),
                IsSensitive = definition.IsSensitive,
                IsValueMasked = isValueMasked,
                IsInherited = definition.IsInherited,
                IsVisibleToClients = definition.IsVisibleToClients,
                AllowedScopes = definition.AllowedScopes,
                OrderNum = definition.OrderNum
            };

            if (input.OnlyOverridden && !item.HasOverride)
            {
                continue;
            }

            items.Add(item);
        }

        var result = new SettingGroupResolvedOutputDto
        {
            Id = group.Id,
            GroupName = group.GroupName,
            GroupKey = group.GroupKey,
            Scope = input.Scope,
            ScopeKey = normalizedScopeKey,
            Items = items
        };

        if (cacheable)
        {
            var version = await _cacheVersionProvider.GetVersionAsync();
            var cacheKey = BuildGroupSettingsCacheKey(groupId, input, version);
            var serialized = JsonSerializer.Serialize(result);
            await _distributedCache.SetStringAsync(
                cacheKey,
                serialized,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
        }

        return result;
    }

    [HttpPost]
    [Route("setting-management/group/{groupId}/items/batch-set")]
    public async Task<SettingBatchOperationResultOutputDto> BatchSetGroupValuesAsync(Guid groupId, SettingGroupBatchSetInputVo input)
    {
        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        await EnsureGroupExistsAsync(groupId);

        var normalizedScopeKey = NormalizeScopeKey(input.Scope, input.ScopeKey);
        var affected = 0;
        var keys = input.Items
            .Where(x => !string.IsNullOrWhiteSpace(x.SettingKey))
            .Select(x => x.SettingKey.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var key in keys)
        {
            var valueInput = input.Items.First(x => string.Equals(x.SettingKey.Trim(), key, StringComparison.OrdinalIgnoreCase));
            var definition = await EnsureDefinitionInGroupAsync(groupId, key);

            if (!IsScopeAllowed(definition, input.Scope))
            {
                throw new UserFriendlyException($"Scope {input.Scope} is not allowed for setting: {key}");
            }

            var existing = await ResolveCurrentRecordAsync(definition, input.Scope, normalizedScopeKey);
            var encryptedValue = EncryptWhenSensitive(valueInput.SettingValue, definition.IsSensitive);

            if (existing is null)
            {
                var newEntity = new SettingDefinition
                {
                    Id = Guid.NewGuid(),
                    SettingName = definition.SettingName,
                    DisplayName = definition.DisplayName,
                    SettingKey = definition.SettingKey,
                    SettingValue = encryptedValue,
                    SettingType = definition.SettingType,
                    GroupId = definition.GroupId,
                    Description = definition.Description,
                    DefaultValue = definition.DefaultValue,
                    IsInherited = definition.IsInherited,
                    IsVisibleToClients = definition.IsVisibleToClients,
                    AllowedScopes = definition.AllowedScopes,
                    OrderNum = definition.OrderNum,
                    Scope = input.Scope,
                    ScopeKey = normalizedScopeKey,
                    IsSensitive = definition.IsSensitive,
                    CreationTime = DateTime.UtcNow,
                    LastModificationTime = DateTime.UtcNow
                };

                await _settingStore.InsertAsync(newEntity);
                affected++;
                continue;
            }

            existing.SettingValue = encryptedValue;
            existing.LastModificationTime = DateTime.UtcNow;
            await _settingStore.UpdateAsync(existing);
            affected++;
        }

        if (affected > 0)
        {
            await NotifySettingChangedAsync(groupId, null);
        }

        return new SettingBatchOperationResultOutputDto
        {
            AffectedCount = affected
        };
    }

    [HttpPost]
    [Route("setting-management/group/{groupId}/items/batch-reset")]
    public async Task<SettingBatchOperationResultOutputDto> BatchResetGroupValuesAsync(Guid groupId, SettingGroupBatchResetInputVo input)
    {
        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        await EnsureGroupExistsAsync(groupId);

        var normalizedScopeKey = NormalizeScopeKey(input.Scope, input.ScopeKey);
        var keys = input.SettingKeys
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (keys.Count == 0)
        {
            var definitions = await _settingStore.GetListAsync(null, null, groupId, SettingScope.Global, null, 0, int.MaxValue);
            keys = definitions.Select(x => x.SettingKey).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        var affected = 0;
        foreach (var key in keys)
        {
            var definition = await EnsureDefinitionInGroupAsync(groupId, key);

            if (input.Scope == SettingScope.Global)
            {
                var resetValue = definition.DefaultValue ?? string.Empty;
                definition.SettingValue = EncryptWhenSensitive(resetValue, definition.IsSensitive);
                definition.LastModificationTime = DateTime.UtcNow;
                await _settingStore.UpdateAsync(definition);
                affected++;
                continue;
            }

            var existing = await _settingStore.FindByKeyAsync(key, input.Scope, normalizedScopeKey);
            if (existing is null || existing.Id == definition.Id)
            {
                continue;
            }

            await _settingStore.DeleteAsync(existing.Id);
            affected++;
        }

        if (affected > 0)
        {
            await NotifySettingChangedAsync(groupId, null);
        }

        return new SettingBatchOperationResultOutputDto
        {
            AffectedCount = affected
        };
    }

    [HttpGet]
    [Route("setting-management")]
    public async Task<PagedResultDto<SettingGetListOutputDto>> GetListAsync(SettingGetListInputVo input)
    {
        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        await EnsureGroupExistsWhenSpecifiedAsync(input.GroupId);

        var skipCount = NormalizeSkipCount(input.SkipCount, input.MaxResultCount);
        var total = await _settingStore.GetCountAsync(input.SettingKey, input.SettingName, input.GroupId, input.Scope, input.ScopeKey);
        var items = await _settingStore.GetListAsync(input.SettingKey, input.SettingName, input.GroupId, input.Scope, input.ScopeKey, skipCount, input.MaxResultCount);
        var groups = (await _settingGroupStore.GetListAsync()).ToDictionary(x => x.Id, x => x.GroupName);
        var output = items.Select(item => MapToListOutput(item, groups)).ToList();
        return new PagedResultDto<SettingGetListOutputDto>(total, output);
    }

    [HttpGet]
    [Route("setting-management/by-key")]
    public async Task<SettingGetOutputDto?> GetByKeyAsync(string key, SettingScope scope = SettingScope.Global, string? scopeKey = null)
    {
        EnsureScopeIsValid(scope, scopeKey);
        var entity = await _settingStore.FindByKeyAsync(key, scope, scopeKey);
        if (entity is null)
        {
            return null;
        }

        var groupName = await ResolveGroupNameAsync(entity.GroupId);
        return MapToOutput(entity, groupName);
    }

    [HttpPost]
    [Route("setting-management")]
    public async Task<SettingGetOutputDto> CreateAsync(SettingCreateInputVo input)
    {
        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        await EnsureGroupExistsAsync(input.GroupId);

        if (input.Scope == SettingScope.Global)
        {
            await EnsureGlobalDefinitionKeyNotExistsAsync(input.SettingKey);
        }
        else
        {
            var globalDefinition = await _settingStore.FindByKeyAsync(input.SettingKey, SettingScope.Global, null);
            if (globalDefinition is null)
            {
                throw new UserFriendlyException($"Global setting definition not found: {input.SettingKey}");
            }

            if (globalDefinition.GroupId != input.GroupId)
            {
                throw new UserFriendlyException($"Setting {input.SettingKey} does not belong to group: {input.GroupId}");
            }

            await EnsureKeyNotExistsAsync(input.SettingKey, input.Scope, input.ScopeKey);
        }

        var entity = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            SettingName = input.SettingName.Trim(),
            DisplayName = NormalizeOptionalText(input.DisplayName),
            SettingKey = input.SettingKey.Trim(),
            SettingValue = EncryptWhenSensitive(input.SettingValue, input.IsSensitive),
            SettingType = NormalizeOptionalText(input.SettingType),
            GroupId = input.GroupId,
            Description = NormalizeOptionalText(input.Description),
            DefaultValue = NormalizeOptionalText(input.DefaultValue),
            IsInherited = input.IsInherited,
            IsVisibleToClients = input.IsVisibleToClients,
            AllowedScopes = NormalizeAllowedScopes(input.AllowedScopes),
            OrderNum = input.OrderNum,
            Scope = input.Scope,
            ScopeKey = NormalizeScopeKey(input.Scope, input.ScopeKey),
            IsSensitive = input.IsSensitive,
            CreationTime = DateTime.UtcNow,
            LastModificationTime = DateTime.UtcNow
        };

        var saved = await _settingStore.InsertAsync(entity);
        await NotifySettingChangedAsync(saved.GroupId, saved.SettingKey);
        var groupName = await ResolveGroupNameAsync(saved.GroupId);
        return MapToOutput(saved, groupName);
    }

    [HttpPut]
    [Route("setting-management/{id}")]
    public async Task<SettingGetOutputDto> UpdateAsync(Guid id, SettingUpdateInputVo input)
    {
        var entity = await _settingStore.FindByIdAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Setting not found: {id}");
        }

        EnsureScopeIsValid(input.Scope, input.ScopeKey);
        await EnsureGroupExistsAsync(input.GroupId);

        if (!string.Equals(entity.SettingKey, input.SettingKey, StringComparison.OrdinalIgnoreCase)
            || entity.Scope != input.Scope
            || !string.Equals(entity.ScopeKey, NormalizeScopeKey(input.Scope, input.ScopeKey), StringComparison.OrdinalIgnoreCase))
        {
            await EnsureKeyNotExistsAsync(input.SettingKey, input.Scope, input.ScopeKey);
        }

        entity.SettingName = input.SettingName.Trim();
        entity.DisplayName = NormalizeOptionalText(input.DisplayName);
        entity.SettingKey = input.SettingKey.Trim();
        entity.SettingValue = EncryptWhenSensitive(input.SettingValue, input.IsSensitive);
        entity.SettingType = NormalizeOptionalText(input.SettingType);
        entity.GroupId = input.GroupId;
        entity.Description = NormalizeOptionalText(input.Description);
        entity.DefaultValue = NormalizeOptionalText(input.DefaultValue);
        entity.IsInherited = input.IsInherited;
        entity.IsVisibleToClients = input.IsVisibleToClients;
        entity.AllowedScopes = NormalizeAllowedScopes(input.AllowedScopes);
        entity.OrderNum = input.OrderNum;
        entity.Scope = input.Scope;
        entity.ScopeKey = NormalizeScopeKey(input.Scope, input.ScopeKey);
        entity.IsSensitive = input.IsSensitive;
        entity.LastModificationTime = DateTime.UtcNow;

        var updated = await _settingStore.UpdateAsync(entity);
        await NotifySettingChangedAsync(updated.GroupId, updated.SettingKey);
        var groupName = await ResolveGroupNameAsync(updated.GroupId);
        return MapToOutput(updated, groupName);
    }

    [HttpDelete]
    [Route("setting-management/{id}")]
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _settingStore.FindByIdAsync(id);
        if (entity is null)
        {
            return;
        }

        if (entity.Scope == SettingScope.Global)
        {
            await _settingStore.DeleteBySettingKeyAsync(entity.SettingKey);
        }
        else
        {
            await _settingStore.DeleteAsync(id);
        }

        await NotifySettingChangedAsync(entity.GroupId, entity.SettingKey);
    }

    [HttpDelete]
    [Route("setting-management")]
    public async Task DeleteManyAsync(List<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        foreach (var id in ids)
        {
            await DeleteAsync(id);
        }
    }

    private async Task EnsureGlobalDefinitionKeyNotExistsAsync(string settingKey)
    {
        var same = await _settingStore.FindByKeyAsync(settingKey, SettingScope.Global, null);
        if (same is not null)
        {
            throw new UserFriendlyException($"Setting key already exists: {settingKey}");
        }
    }

    private async Task EnsureKeyNotExistsAsync(string settingKey, SettingScope scope, string? scopeKey)
    {
        var sameKeyEntity = await _settingStore.FindByKeyAsync(settingKey, scope, scopeKey);
        if (sameKeyEntity is not null)
        {
            throw new UserFriendlyException($"Setting key already exists: {settingKey}");
        }
    }

    private async Task EnsureGroupExistsAsync(Guid groupId)
    {
        if (await _settingGroupStore.FindByIdAsync(groupId) is null)
        {
            throw new UserFriendlyException($"Setting group not found: {groupId}");
        }
    }

    private async Task EnsureGroupExistsWhenSpecifiedAsync(Guid? groupId)
    {
        if (!groupId.HasValue)
        {
            return;
        }

        await EnsureGroupExistsAsync(groupId.Value);
    }

    private async Task EnsureGroupKeyNotExistsAsync(string groupKey)
    {
        if (await _settingGroupStore.FindByKeyAsync(groupKey) is not null)
        {
            throw new UserFriendlyException($"Setting group key already exists: {groupKey}");
        }
    }

    private static void EnsureScopeIsValid(SettingScope scope, string? scopeKey)
    {
        if (scope == SettingScope.Global)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(scopeKey))
        {
            throw new UserFriendlyException($"ScopeKey is required for scope: {scope}");
        }
    }

    private async Task<SettingDefinition> EnsureDefinitionInGroupAsync(Guid groupId, string settingKey)
    {
        var definition = await _settingStore.FindByKeyAsync(settingKey, SettingScope.Global, null);
        if (definition is null)
        {
            throw new UserFriendlyException($"Setting definition not found: {settingKey}");
        }

        if (definition.GroupId != groupId)
        {
            throw new UserFriendlyException($"Setting {settingKey} does not belong to group: {groupId}");
        }

        return definition;
    }

    private async Task<(string Value, SettingValueSource Source)> ResolveEffectiveValueAsync(
        SettingDefinition definition,
        SettingScope requestedScope,
        string? requestedScopeKey,
        string? tenantScopeKey,
        bool includeSensitive)
    {
        var candidates = BuildResolutionCandidates(requestedScope, requestedScopeKey, tenantScopeKey, definition.IsInherited);
        foreach (var candidate in candidates)
        {
            var entity = candidate.Scope == SettingScope.Global
                ? definition
                : await _settingStore.FindByKeyAsync(definition.SettingKey, candidate.Scope, candidate.ScopeKey);

            if (entity is null)
            {
                continue;
            }

            var value = ReadValue(entity, includeSensitive, maskWhenHidden: true);
            return (value, candidate.Source);
        }

        var fromConfiguration = ResolveConfigurationFallback(definition.SettingKey);
        if (!string.IsNullOrWhiteSpace(fromConfiguration))
        {
            var configValue = definition.IsSensitive && !includeSensitive ? SensitiveMask : fromConfiguration;
            return (configValue, SettingValueSource.Configuration);
        }

        if (!string.IsNullOrWhiteSpace(definition.DefaultValue))
        {
            var defaultValue = definition.IsSensitive && !includeSensitive ? SensitiveMask : definition.DefaultValue;
            return (defaultValue!, SettingValueSource.Default);
        }

        return (string.Empty, SettingValueSource.None);
    }

    private static IReadOnlyList<(SettingScope Scope, string? ScopeKey, SettingValueSource Source)> BuildResolutionCandidates(
        SettingScope requestedScope,
        string? requestedScopeKey,
        string? tenantScopeKey,
        bool isInherited)
    {
        var list = new List<(SettingScope Scope, string? ScopeKey, SettingValueSource Source)>();

        switch (requestedScope)
        {
            case SettingScope.User:
                list.Add((SettingScope.User, requestedScopeKey, SettingValueSource.User));
                if (isInherited && !string.IsNullOrWhiteSpace(tenantScopeKey))
                {
                    list.Add((SettingScope.Tenant, tenantScopeKey.Trim(), SettingValueSource.Tenant));
                }
                if (isInherited)
                {
                    list.Add((SettingScope.Global, null, SettingValueSource.Global));
                }

                break;
            case SettingScope.Tenant:
                list.Add((SettingScope.Tenant, requestedScopeKey, SettingValueSource.Tenant));
                if (isInherited)
                {
                    list.Add((SettingScope.Global, null, SettingValueSource.Global));
                }

                break;
            case SettingScope.Role:
                list.Add((SettingScope.Role, requestedScopeKey, SettingValueSource.Role));
                if (isInherited)
                {
                    list.Add((SettingScope.Global, null, SettingValueSource.Global));
                }

                break;
            default:
                list.Add((SettingScope.Global, null, SettingValueSource.Global));
                break;
        }

        return list;
    }

    private async Task<SettingDefinition?> ResolveCurrentRecordAsync(SettingDefinition definition, SettingScope scope, string? scopeKey)
    {
        if (scope == SettingScope.Global)
        {
            return definition;
        }

        return await _settingStore.FindByKeyAsync(definition.SettingKey, scope, scopeKey);
    }

    private bool HasOverride(SettingDefinition? currentRecord, SettingScope scope)
    {
        if (scope == SettingScope.Global)
        {
            return currentRecord is not null;
        }

        return currentRecord is not null;
    }

    private string EncryptWhenSensitive(string inputValue, bool isSensitive)
    {
        if (!isSensitive)
        {
            return inputValue;
        }

        return _encryptionService.Encrypt(inputValue);
    }

    private string DecryptWhenSensitive(SettingDefinition entity)
    {
        if (!entity.IsSensitive)
        {
            return entity.SettingValue;
        }

        if (string.IsNullOrWhiteSpace(entity.SettingValue))
        {
            return string.Empty;
        }

        try
        {
            return _encryptionService.Decrypt(entity.SettingValue);
        }
        catch
        {
            // Compatibility fallback for historical plaintext/invalid payload rows.
            return entity.SettingValue;
        }
    }

    private string ReadValue(SettingDefinition entity, bool includeSensitive, bool maskWhenHidden)
    {
        if (!entity.IsSensitive)
        {
            return entity.SettingValue;
        }

        if (!includeSensitive)
        {
            return maskWhenHidden ? SensitiveMask : string.Empty;
        }

        return DecryptWhenSensitive(entity);
    }

    private string? ResolveConfigurationFallback(string settingKey)
    {
        return _configuration[$"Settings:{settingKey}"] ?? _configuration[settingKey];
    }

    private async Task NotifySettingChangedAsync(Guid? groupId, string? settingKey)
    {
        var version = await _cacheVersionProvider.BumpAsync();
        await _eventPublisher.PublishAsync(new SettingChangedEto
        {
            Version = version,
            GroupId = groupId,
            SettingKey = settingKey,
            ChangeTime = DateTime.UtcNow
        });
    }

    private async Task<string> ResolveGroupNameAsync(Guid groupId)
    {
        var group = await _settingGroupStore.FindByIdAsync(groupId);
        return group?.GroupName ?? string.Empty;
    }

    private SettingGetOutputDto MapToOutput(SettingDefinition entity, string groupName)
    {
        return new SettingGetOutputDto
        {
            Id = entity.Id,
            SettingName = entity.SettingName,
            SettingKey = entity.SettingKey,
            SettingValue = ReadValue(entity, includeSensitive: false, maskWhenHidden: true),
            SettingType = entity.SettingType,
            GroupId = entity.GroupId,
            GroupName = groupName,
            Scope = entity.Scope,
            ScopeKey = entity.ScopeKey,
            IsSensitive = entity.IsSensitive,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            DefaultValue = entity.IsSensitive ? SensitiveMask : entity.DefaultValue,
            IsInherited = entity.IsInherited,
            IsVisibleToClients = entity.IsVisibleToClients,
            AllowedScopes = entity.AllowedScopes,
            OrderNum = entity.OrderNum
        };
    }

    private SettingGetListOutputDto MapToListOutput(SettingDefinition entity, IReadOnlyDictionary<Guid, string> groups)
    {
        groups.TryGetValue(entity.GroupId, out var groupName);

        return new SettingGetListOutputDto
        {
            Id = entity.Id,
            SettingName = entity.SettingName,
            SettingKey = entity.SettingKey,
            SettingValue = ReadValue(entity, includeSensitive: false, maskWhenHidden: true),
            SettingType = entity.SettingType,
            GroupId = entity.GroupId,
            GroupName = groupName ?? string.Empty,
            Scope = entity.Scope,
            ScopeKey = entity.ScopeKey,
            IsSensitive = entity.IsSensitive,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            DefaultValue = entity.IsSensitive ? SensitiveMask : entity.DefaultValue,
            IsInherited = entity.IsInherited,
            IsVisibleToClients = entity.IsVisibleToClients,
            AllowedScopes = entity.AllowedScopes,
            OrderNum = entity.OrderNum
        };
    }

    private static SettingGroupGetOutputDto MapToGroupOutput(SettingGroup entity)
    {
        return new SettingGroupGetOutputDto
        {
            Id = entity.Id,
            GroupName = entity.GroupName,
            GroupKey = entity.GroupKey,
            Description = entity.Description,
            Sort = entity.Sort,
            CreationTime = entity.CreationTime
        };
    }

    private static bool IsScopeAllowed(SettingDefinition definition, SettingScope scope)
    {
        if (scope == SettingScope.Global)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(definition.AllowedScopes))
        {
            return true;
        }

        var tokens = definition.AllowedScopes
            .Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var token in tokens)
        {
            if (Enum.TryParse<SettingScope>(token, true, out var parsed) && parsed == scope)
            {
                return true;
            }

            if (int.TryParse(token, out var number) && number == (int)scope)
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureGroupInputIsValid(string groupName, string groupKey)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            throw new UserFriendlyException("Setting group name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(groupKey))
        {
            throw new UserFriendlyException("Setting group key cannot be empty.");
        }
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

    private static string? NormalizeOptionalText(string? input)
    {
        return string.IsNullOrWhiteSpace(input) ? null : input.Trim();
    }

    private static string? NormalizeScopeKey(SettingScope scope, string? scopeKey)
    {
        return scope == SettingScope.Global ? null : scopeKey?.Trim();
    }

    private static string? NormalizeAllowedScopes(string? allowedScopes)
    {
        if (string.IsNullOrWhiteSpace(allowedScopes))
        {
            return null;
        }

        var normalized = allowedScopes
            .Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return normalized.Length == 0 ? null : string.Join(',', normalized);
    }

    private static string BuildGroupSettingsCacheKey(Guid groupId, SettingGroupResolveInputVo input, string version)
    {
        return $"SettingManagement:Resolved:{version}:{groupId:N}:{(int)input.Scope}:{input.ScopeKey}:{input.TenantScopeKey}:{input.IncludeSensitive}:{input.OnlyOverridden}";
    }
}
