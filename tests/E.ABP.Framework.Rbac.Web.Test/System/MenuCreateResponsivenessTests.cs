using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;
using E.ABP.Modules.AdminManagement.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuCreateResponsivenessTests : EABPrameworkRbacTestWebBase
{
    private readonly IMenuService _menuService;

    public MenuCreateResponsivenessTests()
    {
        _menuService = GetRequiredService<IMenuService>();
    }

    [Fact]
    public async Task CreateAsync_Should_Complete_Quickly()
    {
        var createTask = _menuService.CreateAsync(new MenuCreateInputVo
        {
            MenuName = $"测试菜单-{Guid.NewGuid():N}"[..16],
            State = true,
            MenuType = MenuTypeEnum.Menu,
            ParentId = Guid.Empty,
            RouterPath = "/system/menu-test",
            OrderNum = 999
        });

        var completed = await Task.WhenAny(createTask, Task.Delay(TimeSpan.FromSeconds(5)));
        completed.ShouldBe(createTask);

        var created = await createTask;
        created.ShouldNotBeNull();
        created.MenuName.ShouldContain("测试菜单-");
    }
}
