using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using E.ABP.Framework.Settings;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using SettingDefinitionModel = E.ABP.Modules.SettingManagement.Domain.Models.SettingDefinition;

namespace E.ABP.Modules.SettingManagement.SqlSugarCore.DataSeeds;

public class SettingDefinitionDataSeed : IDataSeedContributor, ITransientDependency
{
    private readonly ISettingDefinitionDescriptorProvider _descriptorProvider;
    private readonly ISettingGroupStore _settingGroupStore;
    private readonly ISettingStore _settingStore;

    public SettingDefinitionDataSeed(
        ISettingDefinitionDescriptorProvider descriptorProvider,
        ISettingGroupStore settingGroupStore,
        ISettingStore settingStore)
    {
        _descriptorProvider = descriptorProvider;
        _settingGroupStore = settingGroupStore;
        _settingStore = settingStore;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var groupDescriptors = _descriptorProvider.GetGroups();
        if (groupDescriptors.Count == 0)
        {
            return;
        }

        var groupMap = await UpsertGroupsAsync(groupDescriptors);
        foreach (var group in groupDescriptors)
        {
            if (!groupMap.TryGetValue(group.GroupKey, out var groupId))
            {
                continue;
            }

            foreach (var setting in group.Settings)
            {
                await UpsertGlobalDefinitionAsync(groupId, setting);
            }
        }
    }

    private async Task<Dictionary<string, Guid>> UpsertGroupsAsync(IReadOnlyList<SettingGroupDefinitionDescriptor> descriptors)
    {
        var result = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var existingGroups = await _settingGroupStore.GetListAsync();
        var existingMap = existingGroups.ToDictionary(x => x.GroupKey, StringComparer.OrdinalIgnoreCase);
        foreach (var descriptor in descriptors)
        {
            if (existingMap.TryGetValue(descriptor.GroupKey, out var existing))
            {
                var changed = false;
                if (!string.Equals(existing.GroupName, descriptor.GroupName, StringComparison.Ordinal))
                {
                    existing.GroupName = descriptor.GroupName;
                    changed = true;
                }

                if (!string.Equals(existing.Description, descriptor.Description, StringComparison.Ordinal))
                {
                    existing.Description = descriptor.Description;
                    changed = true;
                }

                if (existing.Sort != descriptor.Sort)
                {
                    existing.Sort = descriptor.Sort;
                    changed = true;
                }

                if (changed)
                {
                    existing.LastModificationTime = DateTime.UtcNow;
                    await _settingGroupStore.UpdateAsync(existing);
                }

                result[descriptor.GroupKey] = existing.Id;
                continue;
            }

            var created = await _settingGroupStore.InsertAsync(new SettingGroup
            {
                Id = Guid.NewGuid(),
                GroupKey = descriptor.GroupKey,
                GroupName = descriptor.GroupName,
                Description = descriptor.Description,
                Sort = descriptor.Sort,
                CreationTime = DateTime.UtcNow
            });
            result[descriptor.GroupKey] = created.Id;
        }

        return result;
    }

    private async Task UpsertGlobalDefinitionAsync(Guid groupId, SettingDefinitionDescriptor descriptor)
    {
        var existing = await _settingStore.FindByKeyAsync(descriptor.SettingKey, SettingScope.Global, null);
        if (existing is null)
        {
            await _settingStore.InsertAsync(new SettingDefinitionModel
            {
                Id = Guid.NewGuid(),
                GroupId = groupId,
                SettingName = descriptor.SettingName,
                DisplayName = descriptor.DisplayName,
                SettingKey = descriptor.SettingKey,
                SettingValue = descriptor.SeedValue,
                SettingType = descriptor.SettingType,
                Description = descriptor.Description,
                DefaultValue = descriptor.DefaultValue,
                IsInherited = descriptor.IsInherited,
                IsVisibleToClients = descriptor.IsVisibleToClients,
                AllowedScopes = descriptor.AllowedScopes,
                OrderNum = descriptor.OrderNum,
                Scope = SettingScope.Global,
                ScopeKey = null,
                IsSensitive = descriptor.IsSensitive,
                CreationTime = DateTime.UtcNow,
                LastModificationTime = DateTime.UtcNow
            });
            return;
        }

        var shouldUpdate = false;
        if (existing.GroupId != groupId)
        {
            existing.GroupId = groupId;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.SettingName, descriptor.SettingName, StringComparison.Ordinal))
        {
            existing.SettingName = descriptor.SettingName;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.DisplayName, descriptor.DisplayName, StringComparison.Ordinal))
        {
            existing.DisplayName = descriptor.DisplayName;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.SettingType, descriptor.SettingType, StringComparison.Ordinal))
        {
            existing.SettingType = descriptor.SettingType;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.Description, descriptor.Description, StringComparison.Ordinal))
        {
            existing.Description = descriptor.Description;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.DefaultValue, descriptor.DefaultValue, StringComparison.Ordinal))
        {
            existing.DefaultValue = descriptor.DefaultValue;
            shouldUpdate = true;
        }

        if (!string.Equals(existing.AllowedScopes, descriptor.AllowedScopes, StringComparison.Ordinal))
        {
            existing.AllowedScopes = descriptor.AllowedScopes;
            shouldUpdate = true;
        }

        if (existing.IsInherited != descriptor.IsInherited)
        {
            existing.IsInherited = descriptor.IsInherited;
            shouldUpdate = true;
        }

        if (existing.IsVisibleToClients != descriptor.IsVisibleToClients)
        {
            existing.IsVisibleToClients = descriptor.IsVisibleToClients;
            shouldUpdate = true;
        }

        if (existing.OrderNum != descriptor.OrderNum)
        {
            existing.OrderNum = descriptor.OrderNum;
            shouldUpdate = true;
        }

        if (existing.IsSensitive != descriptor.IsSensitive)
        {
            existing.IsSensitive = descriptor.IsSensitive;
            shouldUpdate = true;
        }

        if (existing.Scope != SettingScope.Global)
        {
            existing.Scope = SettingScope.Global;
            shouldUpdate = true;
        }

        if (existing.ScopeKey is not null)
        {
            existing.ScopeKey = null;
            shouldUpdate = true;
        }

        if (shouldUpdate)
        {
            existing.LastModificationTime = DateTime.UtcNow;
            await _settingStore.UpdateAsync(existing);
        }
    }

}
