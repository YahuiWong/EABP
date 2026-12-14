using Shouldly;
using Xunit;
using LegacyMenuService = E.ABP.Framework.Rbac.Application.Contracts.IServices.IMenuService;
using NewMenuService = E.ABP.Modules.AdminManagement.Application.Contracts.IServices.IMenuService;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuLegacyContractCompatibilityTests : EABPrameworkRbacTestWebBase
{
    [Fact]
    public async Task Legacy_Menu_Contract_Should_Be_Resolvable_And_Work()
    {
        var legacyMenuService = GetRequiredService<LegacyMenuService>();
        var newMenuService = GetRequiredService<NewMenuService>();

        legacyMenuService.ShouldNotBeNull();
        newMenuService.ShouldNotBeNull();

        var legacyOptions = await legacyMenuService.GetOptionsAsync(onlyParent: true);
        var newOptions = await newMenuService.GetOptionsAsync(onlyParent: true);

        legacyOptions.Count.ShouldBe(newOptions.Count);
        legacyOptions.Count.ShouldBeGreaterThan(0);
    }
}
