using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Shared.Resources;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class RbacResourceDefinitionTests : EABPrameworkRbacTestBase
{
    [Fact]
    public void DescriptorProvider_Should_Contain_Admin_Menu_Resource()
    {
        var provider = ServiceProvider.GetRequiredService<IRbacResourceDefinitionDescriptorProvider>();

        var resources = provider.GetResources();

        resources.Any(x => x.ResourceCode == "admin.system.menu").ShouldBeTrue();
        var menuResource = resources.Single(x => x.ResourceCode == "admin.system.menu");
        menuResource.Actions.Any(x => x.ActionCode == "system:menu:list").ShouldBeTrue();
        menuResource.Actions.Any(x => x.ActionCode == "system:menu:add").ShouldBeTrue();
    }

    [Fact]
    public async Task AppService_Should_Return_Resource_Definitions()
    {
        var appService = ServiceProvider.GetRequiredService<IRbacResourceDefinitionService>();

        var resources = await appService.GetListAsync();

        resources.Any(x => x.ResourceCode == "admin.system.user").ShouldBeTrue();
        var userResource = resources.Single(x => x.ResourceCode == "admin.system.user");
        userResource.Actions.Any(x => x.ActionCode == "system:user:resetPwd").ShouldBeTrue();
    }
}
