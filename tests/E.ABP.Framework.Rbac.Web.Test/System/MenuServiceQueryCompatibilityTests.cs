using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;
using E.ABP.Modules.AdminManagement.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuServiceQueryCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly IMenuService _menuService;

    public MenuServiceQueryCompatibilityTests()
    {
        _menuService = GetRequiredService<IMenuService>();
    }

    [Fact]
    public async Task GetAllList_Should_Respect_MenuName_Filter()
    {
        var filteredTree = await _menuService.GetAllListAsync(new MenuGetListInputVo
        {
            MenuName = "设置分组管理"
        });

        var flattened = FlattenMenus(filteredTree).ToList();
        flattened.Count.ShouldBeGreaterThan(0);
        flattened.Any(x => x.MenuName.Contains("设置分组管理")).ShouldBeTrue();
        flattened.Any(x => x.MenuName.Contains("用户管理")).ShouldBeFalse();
    }

    [Fact]
    public async Task GetOptions_OnlyParent_Should_Exclude_Button_Menus()
    {
        var allMenus = await _menuService.GetAllListAsync(new MenuGetListInputVo());
        var buttonIds = FlattenMenus(allMenus)
            .Where(x => x.MenuType == MenuTypeEnum.Component)
            .Where(x => x.Id.HasValue)
            .Select(x => x.Id!.Value)
            .ToHashSet();

        buttonIds.Count.ShouldBeGreaterThan(0);

        var parentOnlyOptions = await _menuService.GetOptionsAsync(onlyParent: true);
        var optionIds = FlattenOptions(parentOnlyOptions).ToHashSet();

        optionIds.Intersect(buttonIds).Any().ShouldBeFalse();
    }

    private static IEnumerable<MenuGetListOutputDto> FlattenMenus(IEnumerable<MenuGetListOutputDto> source)
    {
        foreach (var item in source)
        {
            yield return item;
            if (item.Children?.Count > 0)
            {
                foreach (var child in FlattenMenus(item.Children))
                {
                    yield return child;
                }
            }
        }
    }

    private static IEnumerable<Guid> FlattenOptions(IEnumerable<OptionResponse<Guid>> source)
    {
        foreach (var item in source)
        {
            yield return item.value;
            if (item.children?.Count > 0)
            {
                foreach (var child in FlattenOptions(item.children))
                {
                    yield return child;
                }
            }
        }
    }
}
