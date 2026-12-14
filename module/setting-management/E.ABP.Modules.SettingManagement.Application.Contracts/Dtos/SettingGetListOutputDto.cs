using Volo.Abp.Application.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGetListOutputDto : EntityDto<Guid>
{
    public string SettingName { get; set; } = string.Empty;

    public string SettingKey { get; set; } = string.Empty;

    public string SettingValue { get; set; } = string.Empty;

    public string? SettingType { get; set; }

    public Guid GroupId { get; set; }

    public string GroupName { get; set; } = string.Empty;

    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }

    public bool IsSensitive { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string? DefaultValue { get; set; }

    public bool IsInherited { get; set; }

    public bool IsVisibleToClients { get; set; }

    public string? AllowedScopes { get; set; }

    public int OrderNum { get; set; }
}
