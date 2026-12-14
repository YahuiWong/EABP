using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Settings;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class LdapAdSettingDefinitionsTests : EABPrameworkRbacTestWebBase
{
    private readonly ISettingDefinitionDescriptorProvider _descriptorProvider;

    public LdapAdSettingDefinitionsTests()
    {
        _descriptorProvider = GetRequiredService<ISettingDefinitionDescriptorProvider>();
    }

    [Fact]
    public void LdapAd_Group_And_Definitions_Should_Be_Exposed()
    {
        var groups = _descriptorProvider.GetGroups().ToList();
        var group = groups.FirstOrDefault(x => x.GroupKey == LdapAdSettingConst.GroupKey);

        group.ShouldNotBeNull();
        group!.Settings.Any(x => x.SettingKey == LdapAdSettingConst.ServerKey).ShouldBeTrue();
        group.Settings.Any(x => x.SettingKey == LdapAdSettingConst.BindPasswordKey && x.IsSensitive).ShouldBeTrue();
        group.Settings.Any(x => x.SettingKey == LdapAdSettingConst.AutoCreateUserKey).ShouldBeTrue();
    }
}
