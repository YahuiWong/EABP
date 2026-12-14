using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.AspNetCore.Http;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Caching;
using Xunit;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Application.Services.System;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Caches;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Test;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.Email.Caches;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Test.System
{
    public class AccountFrameworkRbacTest : EABPrameworkRbacTestWebBase
    {

        private IAccountService _accountService;
        private ISqlSugarRepository<SysUserAggregateRoot> _userRepository;
        private IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey> _emailVerificationCache;
        private IDistributedCache<ExternalPendingBindingCacheItem, ExternalPendingBindingCacheKey> _externalPendingBindingCache;
        private readonly ISettingManagementService _settingManagementService;
        public AccountFrameworkRbacTest()
        {
            _accountService = GetRequiredService<IAccountService>();
            _userRepository = GetRequiredService<ISqlSugarRepository<SysUserAggregateRoot>>();
            _emailVerificationCache = GetRequiredService<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>();
            _externalPendingBindingCache = GetRequiredService<IDistributedCache<ExternalPendingBindingCacheItem, ExternalPendingBindingCacheKey>>();
            _settingManagementService = GetRequiredService<ISettingManagementService>();
        }

        /// <summary>
        /// 注册
        /// </summary>
        [Fact]
        public async Task Register_Test()
        {
            var userName = $"RegisterTest_{Guid.NewGuid():N}".Substring(0, 28);
            var phone = long.Parse($"15{Random.Shared.NextInt64(100000000, 999999999)}");
            await _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName, Password = "123456", Phone = phone });
            var user = await _userRepository._DbQueryable.Where(user => user.Username == userName).FirstAsync();
            user.ShouldNotBeNull();
            user.JudgePassword("123456").ShouldBeTrue();
        }

        /// <summary>
        /// 用户名重复注册
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Register_UserNameRepeat_Error_Test()
        {
            var userName = $"RegisterRepeat_{Guid.NewGuid():N}".Substring(0, 28);
            await _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName, Password = "123456", Phone = long.Parse($"15{Random.Shared.NextInt64(100000000, 999999999)}") });
            var ex = await Should.ThrowAsync<UserFriendlyException>(() =>
                _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName, Password = "123456", Phone = long.Parse($"15{Random.Shared.NextInt64(100000000, 999999999)}") }));
            ex.Message.ShouldBe(UserConst.Exist);
        }

        /// <summary>
        /// 电话号码重复注册
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Register_PhoneRepeat_Error_Test()
        {
            var phone = long.Parse($"15{Random.Shared.NextInt64(100000000, 999999999)}");
            var userName1 = $"RegisterPhoneA_{Guid.NewGuid():N}".Substring(0, 28);
            var userName2 = $"RegisterPhoneB_{Guid.NewGuid():N}".Substring(0, 28);
            await _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName1, Password = "123456", Phone = phone });
            var ex = await Should.ThrowAsync<UserFriendlyException>(() =>
                _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName2, Password = "123456", Phone = phone }));
            ex.Message.ShouldBe(UserConst.Phone_Repeat);
        }


        /// <summary>
        /// 登录测试
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Login_Test()
        {
            var userName = $"LoginTest_{Guid.NewGuid():N}".Substring(0, 28);
            var phone = long.Parse($"13{Random.Shared.NextInt64(100000000, 999999999)}");
            await _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName, Password = "123456", Phone = phone });
            var result = await _accountService.PostLoginAsync(new LoginInputVo { UserName = userName, Password = "123456" });

            result.GetType().GetProperty("Token").GetValue(result, null).ToString().ShouldNotBeNull();
            result.GetType().GetProperty("RefreshToken").GetValue(result, null).ToString().ShouldNotBeNull();
        }

        /// <summary>
        /// 邮箱登录测试
        /// </summary>
        [Fact]
        public async Task Login_By_Email_Test()
        {
            var userName = $"LoginEmail_{Guid.NewGuid():N}".Substring(0, 28);
            var phone = long.Parse($"13{Random.Shared.NextInt64(100000000, 999999999)}");
            await _accountService.PostRegisterAsync(new RegisterDto { UserName = userName, Password = "123456", Phone = phone });

            var user = await _userRepository._DbQueryable.Where(x => x.Username == userName).FirstAsync();
            user.ShouldNotBeNull();
            var email = $"{userName}@example.com";
            user.Email = email;
            await _userRepository.UpdateAsync(user);

            var result = await _accountService.PostLoginAsync(new LoginInputVo { UserName = email.ToUpperInvariant(), Password = "123456" });
            result.GetType().GetProperty("Token").GetValue(result, null).ToString().ShouldNotBeNull();
            result.GetType().GetProperty("RefreshToken").GetValue(result, null).ToString().ShouldNotBeNull();
        }

        [Fact]
        public async Task Login_By_Ldap_Should_Auto_Create_Local_User_And_Reuse_It()
        {
            const string ldapUserName = "ldapops";
            await ConfigureLdapSettingsAsync(autoCreateUser: true);
            await _userRepository.DeleteAsync(x => x.Username == ldapUserName);

            var firstLogin = await _accountService.PostLoginAsync(new LoginInputVo
            {
                UserName = ldapUserName,
                Password = "admin"
            });
            firstLogin.Token.ShouldNotBeNullOrWhiteSpace();
            firstLogin.RefreshToken.ShouldNotBeNullOrWhiteSpace();

            var createdUser = await _userRepository._DbQueryable.Where(x => x.Username == ldapUserName).FirstAsync();
            createdUser.ShouldNotBeNull();
            createdUser.Email.ShouldBe("ldapops@eabp.local");

            var secondLogin = await _accountService.PostLoginAsync(new LoginInputVo
            {
                UserName = ldapUserName,
                Password = "admin"
            });
            secondLogin.Token.ShouldNotBeNullOrWhiteSpace();
            secondLogin.RefreshToken.ShouldNotBeNullOrWhiteSpace();
        }

        /// <summary>
        /// 邮箱注册测试（无手机号）
        /// </summary>
        [Fact]
        public async Task Register_By_Email_Only_Test()
        {
            var userName = $"RegisterEmail_{Guid.NewGuid():N}".Substring(0, 24);
            var email = $"{userName}@example.com";
            const string emailCode = "123456";
            await PrepareRegisterEmailCodeAsync(email, emailCode);

            await _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = userName,
                Password = "123456",
                Email = email,
                EmailCode = emailCode
            });

            var result = await _accountService.PostEmailLoginAsync(new EmailLoginInputDto
            {
                Email = email,
                Password = "123456"
            });

            result.GetType().GetProperty("Token").GetValue(result, null).ToString().ShouldNotBeNull();
            result.GetType().GetProperty("RefreshToken").GetValue(result, null).ToString().ShouldNotBeNull();
        }

        /// <summary>
        /// 手机密码登录测试
        /// </summary>
        [Fact]
        public async Task Login_By_Phone_Password_Test()
        {
            var userName = $"LoginPhone_{Guid.NewGuid():N}".Substring(0, 24);
            var phone = long.Parse($"16{Random.Shared.NextInt64(100000000, 999999999)}");
            await _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = userName,
                Password = "123456",
                Phone = phone
            });

            var result = await _accountService.PostPhoneLoginAsync(new PhoneLoginInputDto
            {
                Phone = phone,
                Password = "123456"
            });

            result.GetType().GetProperty("Token").GetValue(result, null).ToString().ShouldNotBeNull();
            result.GetType().GetProperty("RefreshToken").GetValue(result, null).ToString().ShouldNotBeNull();
        }

        /// <summary>
        /// 第三方绑定状态检查 + 第三方ID登录
        /// </summary>
        [Fact]
        public async Task External_Binding_Check_And_Login_Test()
        {
            var userName = $"OauthLogin_{Guid.NewGuid():N}".Substring(0, 24);
            var email = $"{userName}@example.com";
            var providerUserId = $"gh_{Guid.NewGuid():N}";
            const string emailCode = "123456";
            await PrepareRegisterEmailCodeAsync(email, emailCode);
            await _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = userName,
                Password = "123456",
                Email = email,
                EmailCode = emailCode,
                ExternalProvider = "github",
                ExternalProviderUserId = providerUserId
            });

            var binding = await _accountService.GetExternalBindingStatusAsync("github", providerUserId);
            binding.Exists.ShouldBeTrue();
            binding.UserId.ShouldNotBeNull();

            var result = await _accountService.PostExternalLoginAsync(new ExternalLoginInputDto
            {
                Provider = "github",
                ProviderUserId = providerUserId
            });

            result.GetType().GetProperty("Token").GetValue(result, null).ToString().ShouldNotBeNull();
            result.GetType().GetProperty("RefreshToken").GetValue(result, null).ToString().ShouldNotBeNull();
        }

        /// <summary>
        /// 第三方绑定唯一性校验
        /// </summary>
        [Fact]
        public async Task Register_With_Duplicated_External_Binding_Should_Throw()
        {
            var providerUserId = $"gh_{Guid.NewGuid():N}";
            var firstEmail = $"dup-a-{Guid.NewGuid():N}@example.com";
            var secondEmail = $"dup-b-{Guid.NewGuid():N}@example.com";
            const string firstCode = "123456";
            const string secondCode = "654321";
            await PrepareRegisterEmailCodeAsync(firstEmail, firstCode);
            await PrepareRegisterEmailCodeAsync(secondEmail, secondCode);
            await _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = $"DupBindA_{Guid.NewGuid():N}".Substring(0, 20),
                Password = "123456",
                Email = firstEmail,
                EmailCode = firstCode,
                ExternalProvider = "github",
                ExternalProviderUserId = providerUserId
            });

            var ex = await Should.ThrowAsync<UserFriendlyException>(() => _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = $"DupBindB_{Guid.NewGuid():N}".Substring(0, 20),
                Password = "123456",
                Email = secondEmail,
                EmailCode = secondCode,
                ExternalProvider = "github",
                ExternalProviderUserId = providerUserId
            }));

            ex.Message.ShouldContain("已被绑定");
        }

        [Fact]
        public async Task Register_With_External_Binding_Ticket_Should_Bind_After_Register()
        {
            var providerUserId = $"gh_ticket_{Guid.NewGuid():N}";
            var ticket = Guid.NewGuid().ToString("N");
            var email = $"ticket-{Guid.NewGuid():N}@example.com";
            const string code = "123456";

            await _externalPendingBindingCache.SetAsync(
                new ExternalPendingBindingCacheKey(ticket),
                new ExternalPendingBindingCacheItem
                {
                    Provider = "github",
                    ProviderUserId = providerUserId,
                    DisplayName = "TicketBinding"
                },
                new DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(10)
                });

            await PrepareRegisterEmailCodeAsync(email, code);

            await _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = $"TicketBind_{Guid.NewGuid():N}".Substring(0, 20),
                Password = "123456",
                Email = email,
                EmailCode = code,
                ExternalBindingTicket = ticket
            });

            var binding = await _accountService.GetExternalBindingStatusAsync("github", providerUserId);
            binding.Exists.ShouldBeTrue();
        }

        [Fact]
        public async Task Register_By_Email_Only_Without_Code_Should_Throw()
        {
            var userName = $"RegisterEmailNoCode_{Guid.NewGuid():N}".Substring(0, 20);
            var email = $"{userName}@example.com";

            var ex = await Should.ThrowAsync<UserFriendlyException>(() => _accountService.PostRegisterAsync(new RegisterDto
            {
                UserName = userName,
                Password = "123456",
                Email = email
            }));

            ex.Message.ShouldContain("邮箱验证码");
        }

        /// <summary>
        /// 重置密码
        /// </summary>
        /// <returns></returns>
        [Fact]
        public async Task Reset_Passworld_Test()
        {
            var userName = $"ResetPwd_{Guid.NewGuid():N}".Substring(0, 28);
            var phone = long.Parse($"15{Random.Shared.NextInt64(100000000, 999999999)}");
            await _accountService.PostRegisterAsync(new RegisterDto() { UserName = userName, Password = "123456", Phone = phone });
            var user = await _userRepository._DbQueryable.Where(user => user.Username == userName).FirstAsync();
            await _accountService.RestPasswordAsync(user.Id, new RestPasswordDto { Password = "654321abc" });
            var result = await _accountService.PostLoginAsync(new LoginInputVo { UserName = userName, Password = "654321abc" });

        }

        private async Task PrepareRegisterEmailCodeAsync(string email, string code)
        {
            await _emailVerificationCache.SetAsync(
                new EmailVerificationCodeCacheKey("register", email.Trim().ToLowerInvariant()),
                new EmailVerificationCodeCacheItem(code),
                new DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                });
        }

        private async Task ConfigureLdapSettingsAsync(bool autoCreateUser)
        {
            var group = (await _settingManagementService.GetGroupTabsAsync())
                .First(item => item.GroupKey == LdapAdSettingConst.GroupKey);

            await _settingManagementService.BatchSetGroupValuesAsync(group.Id, new SettingGroupBatchSetInputVo
            {
                Scope = SettingScope.Global,
                Items = new List<SettingBatchValueInputVo>
                {
                    new() { SettingKey = LdapAdSettingConst.EnabledKey, SettingValue = "true" },
                    new() { SettingKey = LdapAdSettingConst.ProviderKey, SettingValue = "ldap" },
                    new() { SettingKey = LdapAdSettingConst.ServerKey, SettingValue = "openldap" },
                    new() { SettingKey = LdapAdSettingConst.PortKey, SettingValue = "389" },
                    new() { SettingKey = LdapAdSettingConst.BaseDnKey, SettingValue = "dc=eabp,dc=local" },
                    new() { SettingKey = LdapAdSettingConst.SearchBaseKey, SettingValue = "ou=users,dc=eabp,dc=local" },
                    new() { SettingKey = LdapAdSettingConst.BindDnKey, SettingValue = "cn=admin,dc=eabp,dc=local" },
                    new() { SettingKey = LdapAdSettingConst.BindPasswordKey, SettingValue = "admin" },
                    new() { SettingKey = LdapAdSettingConst.UserFilterKey, SettingValue = "(uid={0})" },
                    new() { SettingKey = LdapAdSettingConst.DomainKey, SettingValue = "eabp.local" },
                    new() { SettingKey = LdapAdSettingConst.AutoCreateUserKey, SettingValue = autoCreateUser ? "true" : "false" },
                    new() { SettingKey = LdapAdSettingConst.DefaultRoleCodeKey, SettingValue = UserConst.DefaultRoleCode }
                }
            });
        }
    }
}
