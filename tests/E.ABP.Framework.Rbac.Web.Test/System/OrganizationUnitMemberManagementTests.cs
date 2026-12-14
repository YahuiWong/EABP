using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class OrganizationUnitMemberManagementTests : EABPrameworkRbacTestWebBase
{
    private readonly IOrganizationUnitService _organizationUnitService;
    private readonly IUserService _userService;

    public OrganizationUnitMemberManagementTests()
    {
        _organizationUnitService = GetRequiredService<IOrganizationUnitService>();
        _userService = GetRequiredService<IUserService>();
    }

    [Fact]
    public async Task Should_Assign_And_Remove_Members()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var orgUnit = await _organizationUnitService.CreateAsync(new OrganizationUnitCreateInput
        {
            ParentId = Guid.Empty,
            OrganizationUnitName = $"ou-{suffix}",
            OrganizationUnitCode = $"ou-{suffix}",
            State = true
        });

        var user = await _userService.CreateAsync(new UserCreateInputVo
        {
            UserName = $"ou_user_{suffix}",
            Name = $"ou_user_{suffix}",
            Nick = $"ou_user_{suffix}",
            Password = "123456",
            State = true,
            RoleIds = [],
            PostIds = []
        });

        await _organizationUnitService.AssignMembersAsync(orgUnit.Id, new OrganizationUnitMemberAssignInput
        {
            UserIds = [user.Id]
        });

        var members = await _organizationUnitService.GetMemberListAsync(orgUnit.Id, new OrganizationUnitMemberGetListInput
        {
            SkipCount = 0,
            MaxResultCount = 20
        });

        members.Items.Any(x => x.Id == user.Id).ShouldBeTrue();

        await _organizationUnitService.RemoveMembersAsync(orgUnit.Id, new OrganizationUnitMemberAssignInput
        {
            UserIds = [user.Id]
        });

        var removed = await _organizationUnitService.GetMemberListAsync(orgUnit.Id, new OrganizationUnitMemberGetListInput
        {
            SkipCount = 0,
            MaxResultCount = 20
        });

        removed.Items.Any(x => x.Id == user.Id).ShouldBeFalse();
    }
}
