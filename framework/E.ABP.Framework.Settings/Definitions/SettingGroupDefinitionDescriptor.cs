namespace E.ABP.Framework.Settings;

public class SettingGroupDefinitionDescriptor
{
    public string GroupKey { get; set; } = string.Empty;

    public string GroupName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Sort { get; set; }

    public List<SettingDefinitionDescriptor> Settings { get; } = [];
}
