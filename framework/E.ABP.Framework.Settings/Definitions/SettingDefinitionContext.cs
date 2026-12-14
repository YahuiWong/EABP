namespace E.ABP.Framework.Settings;

public class SettingDefinitionContext : ISettingDefinitionContext
{
    private readonly Dictionary<string, SettingGroupDefinitionDescriptor> _groups = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _settingKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SettingDefinition> _definitions = new(StringComparer.OrdinalIgnoreCase);

    public void Add(params SettingDefinition[] definitions)
    {
        if (definitions is null || definitions.Length == 0)
        {
            return;
        }

        foreach (var definition in definitions)
        {
            if (definition is null)
            {
                continue;
            }

            var name = NormalizeRequired(definition.Name, nameof(definition.Name));
            var groupKey = string.IsNullOrWhiteSpace(definition.GroupKey) ? "system" : definition.GroupKey.Trim();
            var groupName = string.IsNullOrWhiteSpace(definition.GroupName) ? "系统设置" : definition.GroupName.Trim();
            var group = AddGroup(groupKey, groupName, definition.GroupDescription, definition.GroupSort);

            var descriptor = new SettingDefinitionDescriptor
            {
                SettingKey = name,
                SettingName = string.IsNullOrWhiteSpace(definition.DisplayName) ? name : definition.DisplayName.Trim(),
                DisplayName = NormalizeOptional(definition.DisplayName),
                Description = NormalizeOptional(definition.Description),
                SettingType = NormalizeOptional(definition.SettingType),
                SeedValue = definition.SeedValue ?? string.Empty,
                DefaultValue = definition.DefaultValue ?? string.Empty,
                IsInherited = definition.IsInherited,
                IsVisibleToClients = definition.IsVisibleToClients,
                AllowedScopes = NormalizeAllowedScopes(definition.AllowedScopes),
                OrderNum = Math.Max(definition.Order, 0),
                IsSensitive = definition.IsEncrypted
            };

            group.AddSetting(descriptor);
            _definitions[name] = definition;
        }
    }

    public SettingDefinition? GetOrNull(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _definitions.GetValueOrDefault(name.Trim());
    }

    public IReadOnlyList<SettingDefinition> GetAll()
    {
        return _definitions.Values.ToList();
    }

    public SettingGroupDefinitionBuilder AddGroup(string groupKey, string groupName, string? description = null, int sort = 0)
    {
        var normalizedGroupKey = NormalizeRequired(groupKey, nameof(groupKey));
        var normalizedGroupName = NormalizeRequired(groupName, nameof(groupName));
        if (!_groups.TryGetValue(normalizedGroupKey, out var group))
        {
            group = new SettingGroupDefinitionDescriptor
            {
                GroupKey = normalizedGroupKey,
                GroupName = normalizedGroupName,
                Description = NormalizeOptional(description),
                Sort = sort
            };
            _groups[normalizedGroupKey] = group;
        }
        else
        {
            group.GroupName = normalizedGroupName;
            group.Description = NormalizeOptional(description);
            group.Sort = sort;
        }

        return new SettingGroupDefinitionBuilder(this, group);
    }

    internal void AddSetting(SettingGroupDefinitionDescriptor group, SettingDefinitionDescriptor setting)
    {
        var normalizedSettingKey = NormalizeRequired(setting.SettingKey, nameof(setting.SettingKey));
        if (!_settingKeys.Add(normalizedSettingKey))
        {
            throw new UserFriendlyException($"Duplicate setting definition key detected: {normalizedSettingKey}");
        }

        setting.SettingKey = normalizedSettingKey;
        setting.SettingName = NormalizeRequired(setting.SettingName, nameof(setting.SettingName));
        setting.DisplayName = NormalizeOptional(setting.DisplayName);
        setting.Description = NormalizeOptional(setting.Description);
        setting.SettingType = NormalizeOptional(setting.SettingType);
        setting.SeedValue = setting.SeedValue ?? string.Empty;
        setting.DefaultValue = setting.DefaultValue ?? string.Empty;
        setting.AllowedScopes = NormalizeAllowedScopes(setting.AllowedScopes);
        if (setting.OrderNum < 0)
        {
            setting.OrderNum = 0;
        }

        group.Settings.Add(setting);
    }

    public IReadOnlyList<SettingGroupDefinitionDescriptor> Build()
    {
        var groups = _groups.Values
            .OrderBy(x => x.Sort)
            .ThenBy(x => x.GroupKey, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var group in groups)
        {
            group.Settings.Sort((x, y) =>
            {
                var orderCompare = x.OrderNum.CompareTo(y.OrderNum);
                if (orderCompare != 0)
                {
                    return orderCompare;
                }

                return StringComparer.OrdinalIgnoreCase.Compare(x.SettingKey, y.SettingKey);
            });
        }

        return groups;
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UserFriendlyException($"{parameterName} cannot be empty.");
        }

        return value.Trim();
    }

    private static string? NormalizeOptional(string? input)
    {
        return string.IsNullOrWhiteSpace(input) ? null : input.Trim();
    }

    private static string? NormalizeAllowedScopes(string? allowedScopes)
    {
        if (string.IsNullOrWhiteSpace(allowedScopes))
        {
            return null;
        }

        var scopes = allowedScopes
            .Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return scopes.Length == 0 ? null : string.Join(',', scopes);
    }
}
