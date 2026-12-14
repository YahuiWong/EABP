using E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;
using E.ABP.Modules.EmailManagement.Application.Options;
using E.ABP.Modules.EmailManagement.Application.Services;
using E.ABP.Modules.EmailManagement.Domain.Managers;
using E.ABP.Modules.EmailManagement.Domain.Models;
using E.ABP.Framework.Email.Caches;
using E.ABP.Modules.EmailManagement.Domain.Shared.Consts;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.EmailManagement.Application.Test;

public class EmailManagementServiceTests
{
    [Fact]
    public async Task EnsureTenantSettingsAsync_Should_Create_Group_And_Missing_Settings()
    {
        var tenantId = Guid.NewGuid();
        var settingService = Substitute.For<ISettingManagementService>();
        settingService.GetGroupListAsync().Returns(new List<SettingGroupGetOutputDto>());
        settingService.CreateGroupAsync(Arg.Any<SettingGroupCreateInputVo>()).Returns(new SettingGroupGetOutputDto
        {
            Id = Guid.NewGuid(),
            GroupKey = EmailSettingConst.GroupKey,
            GroupName = EmailSettingConst.GroupName
        });
        settingService.GetByKeyAsync(Arg.Any<string>(), SettingScope.Tenant, tenantId.ToString())
            .Returns((SettingGetOutputDto?)null);

        var sut = CreateSut(tenantId, settingService: settingService);

        var status = await sut.EnsureTenantSettingsAsync(tenantId);

        await settingService.Received(1).CreateGroupAsync(Arg.Any<SettingGroupCreateInputVo>());
        await settingService.Received(EmailSettingConst.RequiredSettings.Count)
            .CreateAsync(Arg.Is<SettingCreateInputVo>(x => x.Scope == SettingScope.Tenant && x.ScopeKey == tenantId.ToString()));
        status.Items.Count.ShouldBe(EmailSettingConst.RequiredSettings.Count);
    }

    [Fact]
    public async Task GetTenantSettingStatusAsync_Should_Report_Missing_Keys()
    {
        var tenantId = Guid.NewGuid();
        var settingService = Substitute.For<ISettingManagementService>();
        settingService.GetByKeyAsync(Arg.Any<string>(), SettingScope.Tenant, tenantId.ToString())
            .Returns((SettingGetOutputDto?)null);
        settingService.GetByKeyAsync(EmailSettingConst.SmtpHostKey, SettingScope.Tenant, tenantId.ToString())
            .Returns(new SettingGetOutputDto
            {
                Id = Guid.NewGuid(),
                Scope = SettingScope.Tenant,
                ScopeKey = tenantId.ToString(),
                SettingKey = EmailSettingConst.SmtpHostKey,
                SettingValue = "smtp.example.com"
            });

        var sut = CreateSut(tenantId, settingService: settingService);

        var status = await sut.GetTenantSettingStatusAsync(tenantId);

        status.IsConfigured.ShouldBeFalse();
        status.MissingKeys.ShouldContain(EmailSettingConst.PasswordKey);
        status.Items.First(x => x.Key == EmailSettingConst.SmtpHostKey).HasValue.ShouldBeTrue();
    }

    [Fact]
    public async Task SendVerificationCodeAsync_Should_Send_Email_And_Cache_Code()
    {
        var tenantId = Guid.NewGuid();
        var settingService = Substitute.For<ISettingManagementService>();
        settingService.GetGroupListAsync().Returns(new List<SettingGroupGetOutputDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                GroupKey = EmailSettingConst.GroupKey,
                GroupName = EmailSettingConst.GroupName
            }
        });

        settingService.GetByKeyAsync(Arg.Any<string>(), SettingScope.Tenant, tenantId.ToString())
            .Returns(callInfo =>
            {
                var key = callInfo.ArgAt<string>(0);
                return key switch
                {
                    var k when k == EmailSettingConst.SmtpHostKey => NewSetting(k, "smtp.example.com", tenantId),
                    var k when k == EmailSettingConst.SmtpPortKey => NewSetting(k, "587", tenantId),
                    var k when k == EmailSettingConst.EnableSslKey => NewSetting(k, "true", tenantId),
                    var k when k == EmailSettingConst.FromAddressKey => NewSetting(k, "noreply@example.com", tenantId),
                    var k when k == EmailSettingConst.FromNameKey => NewSetting(k, "EABP", tenantId),
                    var k when k == EmailSettingConst.UserNameKey => NewSetting(k, "smtp-user", tenantId),
                    var k when k == EmailSettingConst.PasswordKey => NewSetting(k, "smtp-pass", tenantId),
                    _ => null
                };
            });

        var sender = Substitute.For<IEmailSender>();
        var cache = Substitute.For<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>();
        cache.GetAsync(Arg.Any<EmailVerificationCodeCacheKey>()).Returns((EmailVerificationCodeCacheItem?)null);

        var sut = CreateSut(tenantId, settingService: settingService, sender: sender, verificationCache: cache);

        var output = await sut.SendVerificationCodeAsync(new EmailVerificationSendInput
        {
            Email = "test@example.com",
            Purpose = "register"
        });

        await sender.Received(1).SendAsync(
            Arg.Any<SmtpEmailConfig>(),
            Arg.Is<EmailSendMessage>(x => x.To == "test@example.com" && x.Subject.Contains("REGISTER", StringComparison.OrdinalIgnoreCase)),
            Arg.Any<CancellationToken>());

        await cache.Received(1).SetAsync(
            Arg.Any<EmailVerificationCodeCacheKey>(),
            Arg.Any<EmailVerificationCodeCacheItem>(),
            Arg.Any<DistributedCacheEntryOptions>());

        output.Email.ShouldBe("test@example.com");
        output.ExpiresInSeconds.ShouldBe(600);
    }

    [Fact]
    public async Task ValidateVerificationCodeAsync_Should_Remove_Cache_When_Success()
    {
        var tenantId = Guid.NewGuid();
        var cache = Substitute.For<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>();
        cache.GetAsync(Arg.Any<EmailVerificationCodeCacheKey>()).Returns(new EmailVerificationCodeCacheItem("123456"));

        var sut = CreateSut(tenantId, verificationCache: cache);

        var result = await sut.ValidateVerificationCodeAsync(new EmailVerificationValidateInput
        {
            Email = "test@example.com",
            Purpose = "register",
            Code = "123456"
        });

        result.ShouldBeTrue();
        await cache.Received(1).RemoveAsync(Arg.Any<EmailVerificationCodeCacheKey>());
    }

    private static EmailManagementService CreateSut(
        Guid tenantId,
        ISettingManagementService? settingService = null,
        IEmailSender? sender = null,
        IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>? verificationCache = null,
        IHostEnvironment? hostEnvironment = null)
    {
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns(tenantId);
        currentTenant.IsAvailable.Returns(true);

        return new EmailManagementService(
            settingService ?? Substitute.For<ISettingManagementService>(),
            sender ?? Substitute.For<IEmailSender>(),
            currentTenant,
            verificationCache ?? Substitute.For<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>(),
            Microsoft.Extensions.Options.Options.Create(new EmailManagementOptions
            {
                VerificationCodeExpireSeconds = 600,
                SendCooldownSeconds = 10
            }),
            hostEnvironment ?? CreateHostEnvironment());
    }


    private static IHostEnvironment CreateHostEnvironment(bool isDevelopment = true)
    {
        var hostEnvironment = Substitute.For<IHostEnvironment>();
        hostEnvironment.EnvironmentName.Returns(isDevelopment ? Environments.Development : Environments.Production);
        return hostEnvironment;
    }

    private static SettingGetOutputDto NewSetting(string key, string value, Guid tenantId)
    {
        return new SettingGetOutputDto
        {
            Id = Guid.NewGuid(),
            SettingKey = key,
            SettingName = key,
            SettingValue = value,
            Scope = SettingScope.Tenant,
            ScopeKey = tenantId.ToString()
        };
    }
}
