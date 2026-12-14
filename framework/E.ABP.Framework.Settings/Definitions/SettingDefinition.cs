namespace E.ABP.Framework.Settings;

public class SettingDefinition
{
    public string Name { get; }

    public string? DefaultValue { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public bool IsVisibleToClients { get; set; }

    public bool IsInherited { get; set; } = true;

    public bool IsEncrypted { get; set; }

    public string? GroupKey { get; set; }

    public string? GroupName { get; set; }

    public string? GroupDescription { get; set; }

    public int GroupSort { get; set; }

    public string? SettingType { get; set; }

    public string? AllowedScopes { get; set; }

    public int Order { get; set; }

    public string SeedValue { get; set; } = string.Empty;

    public SettingDefinition(
        string name,
        string? defaultValue = null,
        string? displayName = null,
        string? description = null,
        bool isVisibleToClients = false,
        bool isInherited = true,
        bool isEncrypted = false)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new UserFriendlyException("Setting name cannot be empty.");
        }

        Name = name.Trim();
        DefaultValue = defaultValue;
        DisplayName = displayName;
        Description = description;
        IsVisibleToClients = isVisibleToClients;
        IsInherited = isInherited;
        IsEncrypted = isEncrypted;
    }

    public SettingDefinition WithGroup(string groupKey, string groupName, string? groupDescription = null, int sort = 0)
    {
        if (string.IsNullOrWhiteSpace(groupKey))
        {
            throw new UserFriendlyException("Group key cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(groupName))
        {
            throw new UserFriendlyException("Group name cannot be empty.");
        }

        GroupKey = groupKey.Trim();
        GroupName = groupName.Trim();
        GroupDescription = string.IsNullOrWhiteSpace(groupDescription) ? null : groupDescription.Trim();
        GroupSort = sort < 0 ? 0 : sort;
        return this;
    }

    public SettingDefinition WithSettingType(string? settingType)
    {
        SettingType = string.IsNullOrWhiteSpace(settingType) ? null : settingType.Trim();
        return this;
    }

    public SettingDefinition WithAllowedScopes(string? allowedScopes)
    {
        AllowedScopes = string.IsNullOrWhiteSpace(allowedScopes) ? null : allowedScopes.Trim();
        return this;
    }

    public SettingDefinition WithOrder(int order)
    {
        Order = Math.Max(0, order);
        return this;
    }

    public SettingDefinition WithSeedValue(string? seedValue)
    {
        SeedValue = seedValue ?? string.Empty;
        return this;
    }
}
