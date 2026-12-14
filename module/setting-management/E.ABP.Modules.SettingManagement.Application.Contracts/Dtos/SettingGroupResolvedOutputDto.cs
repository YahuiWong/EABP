using Volo.Abp.Application.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGroupResolvedOutputDto : EntityDto<Guid>
{
    public string GroupName { get; set; } = string.Empty;

    public string GroupKey { get; set; } = string.Empty;

    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public IReadOnlyList<SettingResolvedItemOutputDto> Items { get; set; } = [];
}
