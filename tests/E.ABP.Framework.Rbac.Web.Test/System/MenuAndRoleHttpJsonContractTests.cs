using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuAndRoleHttpJsonContractTests : AdminWebHostSmokeTestBase
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public MenuAndRoleHttpJsonContractTests()
    {
        _jsonSerializerOptions = GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
    }

    [Fact]
    public void Menu_Output_Serialization_Should_Use_CamelCase_And_String_Enums()
    {
        var menuId = Guid.NewGuid();
        var payload = new MenuGetOutputDto
        {
            Id = menuId,
            ParentId = Guid.Empty,
            MenuName = "菜单管理",
            MenuType = MenuTypeEnum.Menu,
            RouterName = "SystemMenu",
            RouterPath = "/system/menu",
            Component = "system/menu/index",
            Visible = true,
            State = true,
            AlwaysShow = false
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("id").GetString().ShouldBe(menuId.ToString());
        root.GetProperty("parentId").GetString().ShouldBe(Guid.Empty.ToString());
        root.GetProperty("menuType").GetString().ShouldBe("Menu");
        root.GetProperty("routerPath").GetString().ShouldBe("/system/menu");
        root.TryGetProperty("MenuType", out _).ShouldBeFalse();
        root.TryGetProperty("RouterPath", out _).ShouldBeFalse();
    }

    [Fact]
    public void Role_Output_Serialization_Should_Use_CamelCase_And_String_Enums()
    {
        var deptId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var payload = new RoleGetOutputDto
        {
            Id = roleId,
            RoleName = "审核角色",
            RoleCode = "audit-role",
            DataScope = DataScopeEnum.CUSTOM,
            DeptIds = new List<Guid> { deptId },
            MenuIds = new List<Guid>(),
            State = true
        };

        var json = JsonSerializer.Serialize(payload, _jsonSerializerOptions);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("id").GetString().ShouldBe(roleId.ToString());
        root.GetProperty("dataScope").GetString().ShouldBe("CUSTOM");
        root.GetProperty("deptIds")[0].GetString().ShouldBe(deptId.ToString());
        root.TryGetProperty("DataScope", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("\"Menu\"")]
    [InlineData("2")]
    public void Menu_Input_Deserialization_Should_Accept_String_And_Numeric_Enums(string menuTypeJson)
    {
        var payload = $$"""
        {
          "id": "{{Guid.NewGuid()}}",
          "menuName": "菜单管理",
          "menuType": {{menuTypeJson}},
          "parentId": "{{Guid.Empty}}",
          "routerPath": "/system/menu",
          "state": true,
          "visible": true
        }
        """;

        var result = JsonSerializer.Deserialize<MenuUpdateInputVo>(payload, _jsonSerializerOptions);

        result.ShouldNotBeNull();
        result.MenuType.ShouldBe(MenuTypeEnum.Menu);
        result.ParentId.ShouldBe(Guid.Empty);
        result.RouterPath.ShouldBe("/system/menu");
    }

    [Theory]
    [InlineData("\"CUSTOM\"")]
    [InlineData("1")]
    public void Role_Input_Deserialization_Should_Accept_String_And_Numeric_Enums(string dataScopeJson)
    {
        var roleId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var payload = $$"""
        {
          "roleId": "{{roleId}}",
          "deptIds": ["{{deptId}}"],
          "dataScope": {{dataScopeJson}}
        }
        """;

        var result = JsonSerializer.Deserialize<UpdateDataScopeInput>(payload, _jsonSerializerOptions);

        result.ShouldNotBeNull();
        result.RoleId.ShouldBe(roleId);
        result.DataScope.ShouldBe(DataScopeEnum.CUSTOM);
        result.DeptIds.ShouldContain(deptId);
    }
}
