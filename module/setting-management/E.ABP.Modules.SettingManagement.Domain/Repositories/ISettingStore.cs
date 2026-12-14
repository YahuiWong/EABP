using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Domain.Repositories;

public interface ISettingStore
{
    Task<IReadOnlyList<SettingDefinition>> GetListAsync(string? settingKey, string? settingName, Guid? groupId, SettingScope scope, string? scopeKey, int skipCount, int maxResultCount);

    Task<int> GetCountAsync(string? settingKey, string? settingName, Guid? groupId, SettingScope scope, string? scopeKey);

    Task<int> GetCountByGroupIdAsync(Guid groupId);

    Task<int> GetDefinitionCountByGroupIdAsync(Guid groupId);

    Task<SettingDefinition?> FindByIdAsync(Guid id);

    Task<SettingDefinition?> FindByKeyAsync(string key, SettingScope scope, string? scopeKey);

    Task<SettingDefinition> InsertAsync(SettingDefinition entity);

    Task<SettingDefinition> UpdateAsync(SettingDefinition entity);

    Task DeleteAsync(Guid id);

    Task DeleteManyAsync(IReadOnlyCollection<Guid> ids);

    Task DeleteBySettingKeyAsync(string settingKey);
}
