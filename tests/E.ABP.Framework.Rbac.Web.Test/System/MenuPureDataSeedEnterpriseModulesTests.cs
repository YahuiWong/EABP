using E.ABP.Modules.AdminManagement.SqlSugarCore.DataSeeds;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Guids;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuPureDataSeedEnterpriseModulesTests
{
    [Fact]
    public void GetSeedData_Should_Contain_New_Enterprise_Module_Menus()
    {
        var repository = Substitute.For<ISqlSugarRepository<E.ABP.Framework.Rbac.Domain.Entities.SysMenuAggregateRoot>>();
        var guidGenerator = Substitute.For<IGuidGenerator>();
        guidGenerator.Create().Returns(_ => Guid.NewGuid());

        var seed = new MenuPureDataSeed(repository, guidGenerator);
        var data = seed.GetSeedData();

        data.Any(x => x.PermissionCode == "system:tenant:list" && x.Component == "system/tenant/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:setting:list" && x.Component == "system/setting/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:feature:list" && x.Component == "system/feature/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:language:list" && x.Component == "system/language/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:notification:list" && x.Component == "system/notification/index").ShouldBeFalse();
        data.Any(x => x.PermissionCode == "system:email:list").ShouldBeFalse();
        data.Any(x => x.PermissionCode == "system:workflow:list" && x.Component == "system/workflow/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:bpm:list" && x.Component == "system/bpm/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:report:list" && x.Component == "system/report/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:saas:list" && x.Component == "system/saas/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:payment:list" && x.Component == "system/payment/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:openiddict:list" && x.Component == "system/openiddict/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:texttemplate:list" && x.Component == "system/text-template/index").ShouldBeTrue();
        data.Any(x => x.PermissionCode == "system:cms:list" && x.Component == "system/cms/index").ShouldBeTrue();
    }
}
