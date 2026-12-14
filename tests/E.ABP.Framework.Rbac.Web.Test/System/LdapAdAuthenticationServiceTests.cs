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

public class LdapAdAuthenticationServiceTests
{
    [Fact]
    public async Task TryAuthenticateAsync_Should_Return_Null_When_Directory_Auth_Is_Disabled()
    {
        var settingService = BuildSettingService(enabled: false, autoCreateUser: true);
        var directoryClient = Substitute.For<ILdapAdDirectoryClient>();
        var bindValidator = Substitute.For<ILdapAdBindValidator>();
        var userRepository = Substitute.For<ISqlSugarRepository<SysUserAggregateRoot, Guid>>();

        var service = new LdapAdAuthenticationService(settingService, directoryClient, bindValidator, userRepository);
        var result = await service.TryAuthenticateAsync("ldapops", "admin");

        result.ShouldBeNull();
        await directoryClient.DidNotReceiveWithAnyArgs().SearchUsersAsync(default!, default);
    }

    [Fact]
    public async Task TryAuthenticateAsync_Should_Return_Local_User_Mapping_When_Bind_Succeeds()
    {
        var settingService = BuildSettingService(enabled: true, autoCreateUser: true);
        var directoryClient = Substitute.For<ILdapAdDirectoryClient>();
        var bindValidator = Substitute.For<ILdapAdBindValidator>();
        var userRepository = Substitute.For<ISqlSugarRepository<SysUserAggregateRoot, Guid>>();
        var existingUser = new SysUserAggregateRoot("ldapviewer", "123456", null) { Email = "ldapviewer@eabp.local" };

        directoryClient.SearchUsersAsync(Arg.Any<LdapAdDirectorySearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(new List<LdapAdDirectoryUserEntry>
            {
                new("ldapviewer", "LDAP Viewer", "ldapviewer@eabp.local", "ldapviewer@eabp.local", "uid=ldapviewer,ou=users,dc=eabp,dc=local")
            });
        bindValidator.ValidateAsync(Arg.Any<LdapAdBindValidationRequest>(), Arg.Any<CancellationToken>())
            .Returns(new LdapAdBindValidationResult(true, "fixture bind ok"));
        userRepository.GetListAsync(Arg.Any<Expression<Func<SysUserAggregateRoot, bool>>>())
            .Returns(new List<SysUserAggregateRoot> { existingUser });

        var service = new LdapAdAuthenticationService(settingService, directoryClient, bindValidator, userRepository);
        var result = await service.TryAuthenticateAsync("ldapviewer", "admin");

        result.ShouldNotBeNull();
        result.LocalUserNameCandidate.ShouldBe("ldapviewer");
        result.LocalUserName.ShouldBe("ldapviewer");
        result.AutoCreateUser.ShouldBeTrue();
        result.Email.ShouldBe("ldapviewer@eabp.local");
    }

    [Fact]
    public async Task TryAuthenticateAsync_Should_Return_Null_When_Bind_Fails()
    {
        var settingService = BuildSettingService(enabled: true, autoCreateUser: true);
        var directoryClient = Substitute.For<ILdapAdDirectoryClient>();
        var bindValidator = Substitute.For<ILdapAdBindValidator>();
        var userRepository = Substitute.For<ISqlSugarRepository<SysUserAggregateRoot, Guid>>();

        directoryClient.SearchUsersAsync(Arg.Any<LdapAdDirectorySearchRequest>(), Arg.Any<CancellationToken>())
            .Returns(new List<LdapAdDirectoryUserEntry>
            {
                new("ldapops", "LDAP Ops", "ldapops@eabp.local", "ldapops@eabp.local", "uid=ldapops,ou=users,dc=eabp,dc=local")
            });
        bindValidator.ValidateAsync(Arg.Any<LdapAdBindValidationRequest>(), Arg.Any<CancellationToken>())
            .Returns(new LdapAdBindValidationResult(false, "invalid credential"));
        userRepository.GetListAsync(Arg.Any<Expression<Func<SysUserAggregateRoot, bool>>>())
            .Returns(new List<SysUserAggregateRoot>());

        var service = new LdapAdAuthenticationService(settingService, directoryClient, bindValidator, userRepository);
        var result = await service.TryAuthenticateAsync("ldapops", "wrong-password");

        result.ShouldBeNull();
    }

    private static ISettingManagementService BuildSettingService(bool enabled, bool autoCreateUser)
    {
        var service = Substitute.For<ISettingManagementService>();
        var settings = new Dictionary<string, string>
        {
            [LdapAdSettingConst.EnabledKey] = enabled ? "true" : "false",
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
            [LdapAdSettingConst.DefaultRoleCodeKey] = UserConst.DefaultRoleCode,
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
