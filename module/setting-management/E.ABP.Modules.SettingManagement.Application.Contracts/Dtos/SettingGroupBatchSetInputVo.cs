using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGroupBatchSetInputVo
{
    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public IReadOnlyList<SettingBatchValueInputVo> Items { get; set; } = [];
}
