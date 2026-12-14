using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGroupBatchResetInputVo
{
    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public IReadOnlyList<string> SettingKeys { get; set; } = [];
}
