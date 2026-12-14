using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Config;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class ConfigCrudCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly IConfigService _configService;

    public ConfigCrudCompatibilityTests()
    {
        _configService = GetRequiredService<IConfigService>();
    }

    [Fact]
    public async Task Config_Delete_Should_Not_Be_Returned_By_List()
    {
        var key = $"config-{Guid.NewGuid():N}";
        var created = await _configService.CreateAsync(new ConfigCreateInputVo
        {
            ConfigName = key,
            ConfigKey = key,
            ConfigValue = "value-a",
            ConfigType = "string"
        });

        var beforeDelete = await _configService.GetListAsync(new ConfigGetListInputVo
        {
            ConfigName = key,
            MaxResultCount = 20,
            SkipCount = 0
        });
        beforeDelete.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        await _configService.DeleteAsync(new List<Guid> { created.Id });

        var afterDelete = await _configService.GetListAsync(new ConfigGetListInputVo
        {
            ConfigName = key,
            MaxResultCount = 20,
            SkipCount = 0
        });
        afterDelete.Items.Any(x => x.Id == created.Id).ShouldBeFalse();
    }
}
