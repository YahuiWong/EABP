namespace E.ABP.Framework.Settings;

public class SettingDefinitionDescriptor
{
    public string SettingKey { get; set; } = string.Empty;

    public string SettingName { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string? SettingType { get; set; }

    public string SeedValue { get; set; } = string.Empty;

    public string? DefaultValue { get; set; }

    public bool IsInherited { get; set; } = true;

    public bool IsVisibleToClients { get; set; }

    public string? AllowedScopes { get; set; }

    public int OrderNum { get; set; }

    public bool IsSensitive { get; set; }
}
