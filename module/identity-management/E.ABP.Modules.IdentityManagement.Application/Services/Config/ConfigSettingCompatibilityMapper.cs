using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Config;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Application.Services.Config;

public static class ConfigSettingCompatibilityMapper
{
    public static SettingCreateInputVo ToSettingCreateInput(ConfigCreateInputVo source)
    {
        return new SettingCreateInputVo
        {
            SettingName = source.ConfigName,
            SettingKey = source.ConfigKey,
            SettingValue = source.ConfigValue,
            SettingType = source.ConfigType,
            Scope = SettingScope.Global,
            ScopeKey = null,
            IsSensitive = false
        };
    }

    public static SettingUpdateInputVo ToSettingUpdateInput(ConfigUpdateInputVo source)
    {
        return new SettingUpdateInputVo
        {
            SettingName = source.ConfigName,
            SettingKey = source.ConfigKey,
            SettingValue = source.ConfigValue,
            SettingType = source.ConfigType,
            Scope = SettingScope.Global,
            ScopeKey = null,
            IsSensitive = false
        };
    }

    public static ConfigGetOutputDto ToConfigGetOutput(SettingGetOutputDto source)
    {
        return new ConfigGetOutputDto
        {
            Id = source.Id,
            ConfigName = source.SettingName,
            ConfigKey = source.SettingKey,
            ConfigValue = source.SettingValue,
            ConfigType = source.SettingType
        };
    }

    public static ConfigGetListOutputDto ToConfigGetListOutput(SettingGetListOutputDto source)
    {
        return new ConfigGetListOutputDto
        {
            Id = source.Id,
            ConfigName = source.SettingName,
            ConfigKey = source.SettingKey,
            ConfigValue = source.SettingValue,
            ConfigType = source.SettingType
        };
    }
}
