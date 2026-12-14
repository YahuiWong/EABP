using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.IServices;

public interface ISettingManagementService : IApplicationService, IRemoteService
{
    Task<IReadOnlyList<SettingGroupGetOutputDto>> GetGroupListAsync();

    Task<IReadOnlyList<SettingGroupTabOutputDto>> GetGroupTabsAsync();

    Task<SettingGroupGetOutputDto> CreateGroupAsync(SettingGroupCreateInputVo input);

    Task<SettingGroupGetOutputDto> UpdateGroupAsync(Guid id, SettingGroupUpdateInputVo input);

    Task DeleteGroupAsync(Guid id);

    Task<SettingGroupResolvedOutputDto> GetGroupSettingsAsync(Guid groupId, SettingGroupResolveInputVo input);

    Task<SettingBatchOperationResultOutputDto> BatchSetGroupValuesAsync(Guid groupId, SettingGroupBatchSetInputVo input);

    Task<SettingBatchOperationResultOutputDto> BatchResetGroupValuesAsync(Guid groupId, SettingGroupBatchResetInputVo input);

    Task<PagedResultDto<SettingGetListOutputDto>> GetListAsync(SettingGetListInputVo input);

    Task<SettingGetOutputDto?> GetByKeyAsync(string key, SettingScope scope = SettingScope.Global, string? scopeKey = null);

    Task<SettingGetOutputDto> CreateAsync(SettingCreateInputVo input);

    Task<SettingGetOutputDto> UpdateAsync(Guid id, SettingUpdateInputVo input);

    Task DeleteAsync(Guid id);

    Task DeleteManyAsync(List<Guid> ids);
}
