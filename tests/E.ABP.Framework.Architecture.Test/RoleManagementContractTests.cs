using System.Reflection;
using Shouldly;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Application.Services.System;
using E.ABP.Framework.Rbac.Domain.Authorization;

namespace E.ABP.Framework.Architecture.Test;

public class RoleManagementContractTests
{
    [Fact]
    public void RoleService_Should_Have_Permission_Attributes_On_Key_APIs()
    {
        AssertPermission(nameof(RoleService.GetListAsync), "system:role:list", typeof(RoleGetListInputVo));
        AssertPermission(nameof(RoleService.GetAsync), "system:role:query", typeof(Guid));
        AssertPermission(nameof(RoleService.CreateAsync), "system:role:add", typeof(RoleCreateInputVo));
        AssertPermission(nameof(RoleService.UpdateAsync), "system:role:edit", typeof(Guid), typeof(RoleUpdateInputVo));
        AssertPermission(nameof(RoleService.DeleteAsync), "system:role:remove", typeof(IEnumerable<Guid>));
        AssertPermission(nameof(RoleService.GetMenuidsAsync), "system:role:query", typeof(Guid));
        AssertPermission(nameof(RoleService.UpdateMenus), "system:role:edit", typeof(Guid), typeof(List<Guid>));
        AssertPermission(nameof(RoleService.UpdateDataScopeAsync), "system:role:edit", typeof(UpdateDataScopeInput));
    }

    [Fact]
    public void RoleService_Contract_Should_Expose_DataScope_And_Department_APIs()
    {
        var methods = typeof(IRoleService).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(x => x.Name)
            .ToHashSet(StringComparer.Ordinal);

        methods.ShouldContain(nameof(IRoleService.UpdateDataScopeAsync));
        methods.ShouldContain(nameof(IRoleService.GetMenuidsAsync));
        methods.ShouldContain(nameof(IRoleService.UpdateMenus));
    }

    [Fact]
    public void Role_Dtos_Should_Initialize_Collections()
    {
        var createDto = new RoleCreateInputVo();
        var outputDto = new RoleGetOutputDto();

        createDto.MenuIds.ShouldNotBeNull();
        createDto.DeptIds.ShouldNotBeNull();
        outputDto.MenuIds.ShouldNotBeNull();
        outputDto.DeptIds.ShouldNotBeNull();
    }

    private static void AssertPermission(string methodName, string expectedCode, params Type[] parameterTypes)
    {
        var method = typeof(RoleService).GetMethod(
            methodName,
            BindingFlags.Public | BindingFlags.Instance,
            binder: null,
            types: parameterTypes,
            modifiers: null);
        method.ShouldNotBeNull();

        var attribute = method!.GetCustomAttribute<PermissionAttribute>();
        attribute.ShouldNotBeNull();

        var codeProperty = typeof(PermissionAttribute).GetProperty("Code", BindingFlags.Instance | BindingFlags.NonPublic);
        codeProperty.ShouldNotBeNull();

        var actualCode = codeProperty!.GetValue(attribute) as string;
        actualCode.ShouldBe(expectedCode);
    }
}
