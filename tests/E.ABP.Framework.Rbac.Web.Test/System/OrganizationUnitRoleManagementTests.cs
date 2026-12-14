using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class OrganizationUnitRoleManagementTests : EABPrameworkRbacTestWebBase
{
    private readonly IOrganizationUnitService _organizationUnitService;
    private readonly IRoleService _roleService;

    public OrganizationUnitRoleManagementTests()
    {
        _organizationUnitService = GetRequiredService<IOrganizationUnitService>();
        _roleService = GetRequiredService<IRoleService>();
    }

    [Fact]
    public async Task Should_Assign_And_Remove_Roles()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var orgUnit = await _organizationUnitService.CreateAsync(new OrganizationUnitCreateInput
        {
            ParentId = Guid.Empty,
            OrganizationUnitName = $"ou-role-{suffix}",
            OrganizationUnitCode = $"ou-role-{suffix}",
            State = true
        });

        var role = await _roleService.CreateAsync(new RoleCreateInputVo
        {
            RoleName = $"ou_role_{suffix}",
            RoleCode = $"ou_role_{suffix}",
            State = true,
            DataScope = DataScopeEnum.ALL,
            DeptIds = [],
            MenuIds = []
        });

        await _organizationUnitService.AssignRolesAsync(orgUnit.Id, new OrganizationUnitRoleAssignInput
        {
            RoleIds = [role.Id]
        });

        var roles = await _organizationUnitService.GetRoleListAsync(orgUnit.Id, new OrganizationUnitRoleGetListInput
        {
            SkipCount = 0,
            MaxResultCount = 20
        });

        roles.Items.Any(x => x.Id == role.Id).ShouldBeTrue();

        var roleAfterAssign = await _roleService.GetAsync(role.Id);
        roleAfterAssign.DataScope.ShouldBe(DataScopeEnum.CUSTOM);
        roleAfterAssign.DeptIds.ShouldContain(orgUnit.Id);

        await _organizationUnitService.RemoveRolesAsync(orgUnit.Id, new OrganizationUnitRoleAssignInput
        {
            RoleIds = [role.Id]
        });

        var removed = await _organizationUnitService.GetRoleListAsync(orgUnit.Id, new OrganizationUnitRoleGetListInput
        {
            SkipCount = 0,
            MaxResultCount = 20
        });

        removed.Items.Any(x => x.Id == role.Id).ShouldBeFalse();

        var roleAfterRemove = await _roleService.GetAsync(role.Id);
        roleAfterRemove.DataScope.ShouldBe(DataScopeEnum.ALL);
        roleAfterRemove.DeptIds.ShouldNotContain(orgUnit.Id);
    }
}
