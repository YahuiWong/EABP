using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Config;
using E.ABP.Framework.Rbac.Application.Services.Config;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class ConfigSettingCompatibilityMapperTests
{
    [Fact]
    public void ToSettingCreateInput_Should_Map_Config_Fields()
    {
        var source = new ConfigCreateInputVo
        {
            ConfigName = "SiteName",
            ConfigKey = "site.name",
            ConfigValue = "EABP",
            ConfigType = "string"
        };

        var result = ConfigSettingCompatibilityMapper.ToSettingCreateInput(source);

        result.SettingName.ShouldBe("SiteName");
        result.SettingKey.ShouldBe("site.name");
        result.SettingValue.ShouldBe("EABP");
        result.SettingType.ShouldBe("string");
        result.Scope.ShouldBe(SettingScope.Global);
        result.IsSensitive.ShouldBeFalse();
    }

    [Fact]
    public void ToConfigGetOutput_Should_Map_Setting_Fields()
    {
        var source = new SettingGetOutputDto
        {
            Id = Guid.NewGuid(),
            SettingName = "SiteName",
            SettingKey = "site.name",
            SettingValue = "EABP",
            SettingType = "string"
        };

        var result = ConfigSettingCompatibilityMapper.ToConfigGetOutput(source);

        result.Id.ShouldBe(source.Id);
        result.ConfigName.ShouldBe(source.SettingName);
        result.ConfigKey.ShouldBe(source.SettingKey);
        result.ConfigValue.ShouldBe(source.SettingValue);
        result.ConfigType.ShouldBe(source.SettingType);
    }
}
