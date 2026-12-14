using System.Linq.Expressions;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using E.ABP.Framework.Rbac.Application.Services.System;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using NSubstitute;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Web.Test.System;

public class LdapAdDirectorySearchServiceTests
{
    [Fact]
    public async Task SearchUsers_Should_Mark_Local_Match_When_User_Exists()
    {
        var settingService = BuildSettingService(autoCreateUser: true);
        var directoryClient = Substitute.For<ILdapAdDirectoryClient>();
        var userRepository = Substitute.For<ISqlSugarRepository<SysUserAggregateRoot, Guid>>();
        var existingUser = new SysUserAggregateRoot("ldapviewer", "123456", null) { Email = "ldapviewer@eabp.local" };

        directoryClient.SearchUsersAsync(Arg.Any<LdapAdDirectorySearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(new List<LdapAdDirectoryUserEntry>
            {
                new("ldapviewer", "LDAP Viewer", "ldapviewer@eabp.local", "ldapviewer@eabp.local", "uid=ldapviewer,ou=users,dc=eabp,dc=local")
            });
        userRepository.GetListAsync(Arg.Any<Expression<Func<SysUserAggregateRoot, bool>>>())
            .Returns(new List<SysUserAggregateRoot> { existingUser });

        var service = new LdapAdDirectorySearchService(settingService, directoryClient, userRepository);
        var result = await service.SearchUsersAsync(new LdapAdSearchUsersInput { Keyword = "ldapviewer", MaxResultCount = 10 });

        result.Count.ShouldBe(1);
        result[0].MappingStatus.ShouldBe("matched");
        result[0].LocalUserName.ShouldBe("ldapviewer");
        result[0].MappingMessage.ShouldContain("已匹配本地用户");
    }

    [Fact]
    public async Task SearchUsers_Should_Mark_AutoCreate_When_Local_User_Does_Not_Exist()
    {
        var settingService = BuildSettingService(autoCreateUser: true);
        var directoryClient = Substitute.For<ILdapAdDirectoryClient>();
        var userRepository = Substitute.For<ISqlSugarRepository<SysUserAggregateRoot, Guid>>();

        directoryClient.SearchUsersAsync(Arg.Any<LdapAdDirectorySearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(new List<LdapAdDirectoryUserEntry>
            {
                new("ldapviewer", "LDAP Viewer", "ldapviewer@eabp.local", "ldapviewer@eabp.local", "uid=ldapviewer,ou=users,dc=eabp,dc=local")
            });
        userRepository.GetListAsync(Arg.Any<Expression<Func<SysUserAggregateRoot, bool>>>())
            .Returns(new List<SysUserAggregateRoot>());

        var service = new LdapAdDirectorySearchService(settingService, directoryClient, userRepository);
        var result = await service.SearchUsersAsync(new LdapAdSearchUsersInput { Keyword = "ldapviewer", MaxResultCount = 10 });

        result.Count.ShouldBe(1);
        result[0].MappingStatus.ShouldBe("auto-create");
        result[0].MappingMessage.ShouldContain("自动创建");
    }

    private static ISettingManagementService BuildSettingService(bool autoCreateUser)
    {
        var service = Substitute.For<ISettingManagementService>();
        var settings = new Dictionary<string, string>
        {
            [LdapAdSettingConst.ProviderKey] = "ldap",
            [LdapAdSettingConst.ServerKey] = "openldap",
            [LdapAdSettingConst.PortKey] = "389",
            [LdapAdSettingConst.BaseDnKey] = "dc=eabp,dc=local",
            [LdapAdSettingConst.SearchBaseKey] = "ou=users,dc=eabp,dc=local",
            [LdapAdSettingConst.BindDnKey] = "cn=admin,dc=eabp,dc=local",
            [LdapAdSettingConst.BindPasswordKey] = "admin",
            [LdapAdSettingConst.UserFilterKey] = "(uid={0})",
            [LdapAdSettingConst.DomainKey] = "eabp.local",
            [LdapAdSettingConst.AutoCreateUserKey] = autoCreateUser ? "true" : "false",
        };

        service.GetByKeyAsync(Arg.Any<string>(), SettingScope.Global, null)
            .Returns(callInfo =>
            {
                var key = callInfo.ArgAt<string>(0);
                return settings.TryGetValue(key, out var value)
                    ? new SettingGetOutputDto { SettingKey = key, SettingValue = value }
                    : null;
            });

        return service;
    }
}
