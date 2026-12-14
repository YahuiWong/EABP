using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingResolvedItemOutputDto
{
    public Guid DefinitionId { get; set; }

    public string SettingName { get; set; } = string.Empty;

    public string SettingKey { get; set; } = string.Empty;

    public string? SettingType { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string? DefaultValue { get; set; }

    public string EffectiveValue { get; set; } = string.Empty;

    public string? CurrentValue { get; set; }

    public SettingValueSource ValueSource { get; set; } = SettingValueSource.None;

    public bool HasOverride { get; set; }

    public bool IsSensitive { get; set; }

    public bool IsValueMasked { get; set; }

    public bool IsInherited { get; set; } = true;

    public bool IsVisibleToClients { get; set; }

    public string? AllowedScopes { get; set; }

    public int OrderNum { get; set; }
}
