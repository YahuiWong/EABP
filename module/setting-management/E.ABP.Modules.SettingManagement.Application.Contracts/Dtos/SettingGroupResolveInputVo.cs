using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGroupResolveInputVo
{
    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public string? TenantScopeKey { get; set; }

    public bool IncludeSensitive { get; set; }

    public bool OnlyOverridden { get; set; }

    public string? Keyword { get; set; }
}
