using E.ABP.Modules.SettingManagement.Domain.Models;

namespace E.ABP.Modules.SettingManagement.Domain.Repositories;

public interface ISettingGroupStore
{
    Task<IReadOnlyList<SettingGroup>> GetListAsync();

    Task<SettingGroup?> FindByIdAsync(Guid id);

    Task<SettingGroup?> FindByKeyAsync(string groupKey);

    Task<SettingGroup> InsertAsync(SettingGroup entity);

    Task<SettingGroup> UpdateAsync(SettingGroup entity);

    Task DeleteAsync(Guid id);
}
