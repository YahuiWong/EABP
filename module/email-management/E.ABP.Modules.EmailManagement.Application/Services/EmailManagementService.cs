using System.Text.RegularExpressions;
using E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;
using E.ABP.Modules.EmailManagement.Application.Contracts.IServices;
using E.ABP.Modules.EmailManagement.Application.Options;
using E.ABP.Modules.EmailManagement.Domain.Managers;
using E.ABP.Modules.EmailManagement.Domain.Models;
using E.ABP.Framework.Email.Caches;
using E.ABP.Modules.EmailManagement.Domain.Shared.Consts;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.EmailManagement.Application.Services;

public class EmailManagementService : ApplicationService, IEmailManagementService
{
    private readonly ISettingManagementService _settingManagementService;
    private readonly IEmailSender _emailSender;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey> _verificationCache;
    private readonly EmailManagementOptions _emailManagementOptions;
    private readonly IHostEnvironment _hostEnvironment;

    public EmailManagementService(
        ISettingManagementService settingManagementService,
        IEmailSender emailSender,
        ICurrentTenant currentTenant,
        IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey> verificationCache,
        IOptions<EmailManagementOptions> emailManagementOptions,
        IHostEnvironment hostEnvironment)
    {
        _settingManagementService = settingManagementService;
        _emailSender = emailSender;
        _currentTenant = currentTenant;
        _verificationCache = verificationCache;
        _emailManagementOptions = emailManagementOptions.Value;
        _hostEnvironment = hostEnvironment;
    }

    [HttpPost]
    [Route("email-management/settings/ensure")]
    public async Task<TenantEmailSettingStatusDto> EnsureTenantSettingsAsync(Guid? tenantId = null)
    {
        var scope = ResolveTenantScope(tenantId);
        var group = await EnsureGroupAsync();

        foreach (var definition in EmailSettingConst.RequiredSettings)
        {
            var existing = await _settingManagementService.GetByKeyAsync(definition.Key, SettingScope.Tenant, scope.ScopeKey);
            if (existing is not null)
            {
                continue;
            }

            await _settingManagementService.CreateAsync(new SettingCreateInputVo
            {
                SettingName = definition.Name,
                SettingKey = definition.Key,
                SettingValue = definition.DefaultValue,
                SettingType = definition.Type,
                GroupId = group.Id,
                Scope = SettingScope.Tenant,
                ScopeKey = scope.ScopeKey,
                IsSensitive = definition.IsSensitive
            });
        }

        return await GetTenantSettingStatusAsync(scope.TenantId);
    }

    [HttpGet]
    [Route("email-management/settings/status")]
    public async Task<TenantEmailSettingStatusDto> GetTenantSettingStatusAsync(Guid? tenantId = null)
    {
        var scope = ResolveTenantScope(tenantId);
        var items = new List<EmailSettingStatusItemDto>();
        var missing = new List<string>();

        foreach (var definition in EmailSettingConst.RequiredSettings)
        {
            var setting = await _settingManagementService.GetByKeyAsync(definition.Key, SettingScope.Tenant, scope.ScopeKey);
            var hasValue = setting is not null && !string.IsNullOrWhiteSpace(setting.SettingValue);
            if (definition.IsRequired && !hasValue)
            {
                missing.Add(definition.Key);
            }

            items.Add(new EmailSettingStatusItemDto
            {
                Key = definition.Key,
                Name = definition.Name,
                IsSensitive = definition.IsSensitive,
                IsRequired = definition.IsRequired,
                HasValue = hasValue
            });
        }

        return new TenantEmailSettingStatusDto
        {
            TenantId = scope.TenantId,
            GroupKey = EmailSettingConst.GroupKey,
            GroupName = EmailSettingConst.GroupName,
            IsConfigured = missing.Count == 0,
            MissingKeys = missing,
            Items = items
        };
    }

    [HttpPost]
    [Route("email-management/verification/send")]
    public async Task<EmailVerificationSendOutputDto> SendVerificationCodeAsync(EmailVerificationSendInput input)
    {
        if (!IsEmail(input.Email))
        {
            throw new UserFriendlyException("邮箱格式错误");
        }

        var normalizedPurpose = NormalizePurpose(input.Purpose);
        var normalizedEmail = input.Email.Trim().ToLowerInvariant();
        var cacheKey = new EmailVerificationCodeCacheKey(normalizedPurpose, normalizedEmail);
        var existing = await _verificationCache.GetAsync(cacheKey);
        if (existing is not null && DateTime.UtcNow.Subtract(existing.CreationTime).TotalSeconds < _emailManagementOptions.SendCooldownSeconds)
        {
            throw new UserFriendlyException("验证码发送过于频繁，请稍后再试");
        }

        var scope = ResolveTenantScope();
        var status = await EnsureTenantSettingsAsync(scope.TenantId);
        var code = Random.Shared.Next(100000, 999999).ToString();
        var sentAt = DateTime.UtcNow;
        var debugCode = _hostEnvironment.IsDevelopment() ? code : null;

        if (!status.IsConfigured)
        {
            if (!_hostEnvironment.IsDevelopment())
            {
                throw new UserFriendlyException($"邮件配置未完成，请先配置: {string.Join(",", status.MissingKeys)}");
            }
        }
        else
        {
            var smtpConfig = await BuildSmtpConfigAsync(scope.ScopeKey);
            var subject = $"{normalizedPurpose.ToUpperInvariant()} 验证码";
            var body = $"您的验证码为 <b>{code}</b>，{_emailManagementOptions.VerificationCodeExpireSeconds / 60} 分钟内有效。";

            await _emailSender.SendAsync(smtpConfig, new EmailSendMessage
            {
                To = normalizedEmail,
                Subject = subject,
                Body = body,
                IsHtml = true
            });
        }

        await _verificationCache.SetAsync(
            cacheKey,
            new EmailVerificationCodeCacheItem(code),
            new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromSeconds(_emailManagementOptions.VerificationCodeExpireSeconds)
            });

        return new EmailVerificationSendOutputDto
        {
            Email = normalizedEmail,
            Purpose = normalizedPurpose,
            SentAt = sentAt,
            ExpiresInSeconds = _emailManagementOptions.VerificationCodeExpireSeconds,
            DebugCode = debugCode
        };
    }

    [HttpPost]
    [Route("email-management/verification/validate")]
    public async Task<bool> ValidateVerificationCodeAsync(EmailVerificationValidateInput input)
    {
        var normalizedPurpose = NormalizePurpose(input.Purpose);
        var normalizedEmail = input.Email.Trim().ToLowerInvariant();
        var cacheKey = new EmailVerificationCodeCacheKey(normalizedPurpose, normalizedEmail);
        var item = await _verificationCache.GetAsync(cacheKey);

        if (item is null || !string.Equals(item.Code, input.Code?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("验证码错误或已过期");
        }

        await _verificationCache.RemoveAsync(cacheKey);
        return true;
    }

    private async Task<SmtpEmailConfig> BuildSmtpConfigAsync(string scopeKey)
    {
        var host = await GetRequiredSettingValueAsync(EmailSettingConst.SmtpHostKey, scopeKey);
        var portRaw = await GetRequiredSettingValueAsync(EmailSettingConst.SmtpPortKey, scopeKey);
        var enableSslRaw = await GetRequiredSettingValueAsync(EmailSettingConst.EnableSslKey, scopeKey);
        var fromAddress = await GetRequiredSettingValueAsync(EmailSettingConst.FromAddressKey, scopeKey);
        var fromName = await GetRequiredSettingValueAsync(EmailSettingConst.FromNameKey, scopeKey);
        var userName = await GetRequiredSettingValueAsync(EmailSettingConst.UserNameKey, scopeKey);
        var password = await GetRequiredSettingValueAsync(EmailSettingConst.PasswordKey, scopeKey);

        if (!int.TryParse(portRaw, out var port) || port <= 0)
        {
            throw new UserFriendlyException("Email:SmtpPort 配置无效");
        }

        var enableSsl = true;
        if (!bool.TryParse(enableSslRaw, out enableSsl))
        {
            enableSsl = true;
        }

        return new SmtpEmailConfig
        {
            Host = host,
            Port = port,
            EnableSsl = enableSsl,
            UserName = userName,
            Password = password,
            FromAddress = fromAddress,
            FromName = fromName
        };
    }

    private async Task<string> GetRequiredSettingValueAsync(string key, string scopeKey)
    {
        var setting = await _settingManagementService.GetByKeyAsync(key, SettingScope.Tenant, scopeKey);
        if (setting is null || string.IsNullOrWhiteSpace(setting.SettingValue))
        {
            throw new UserFriendlyException($"缺少邮件配置项: {key}");
        }

        return setting.SettingValue.Trim();
    }

    private async Task<SettingGroupGetOutputDto> EnsureGroupAsync()
    {
        var groups = await _settingManagementService.GetGroupListAsync();
        var existing = groups.FirstOrDefault(x => string.Equals(x.GroupKey, EmailSettingConst.GroupKey, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return existing;
        }

        try
        {
            return await _settingManagementService.CreateGroupAsync(new SettingGroupCreateInputVo
            {
                GroupKey = EmailSettingConst.GroupKey,
                GroupName = EmailSettingConst.GroupName,
                Description = "租户邮件发送配置"
            });
        }
        catch (UserFriendlyException)
        {
            groups = await _settingManagementService.GetGroupListAsync();
            var concurrentCreated = groups.FirstOrDefault(x => string.Equals(x.GroupKey, EmailSettingConst.GroupKey, StringComparison.OrdinalIgnoreCase));
            if (concurrentCreated is null)
            {
                throw;
            }

            return concurrentCreated;
        }
    }

    private (Guid? TenantId, string ScopeKey) ResolveTenantScope(Guid? tenantId = null)
    {
        var resolvedTenantId = tenantId ?? _currentTenant.Id;
        if (!resolvedTenantId.HasValue)
        {
            throw new UserFriendlyException("TenantId 不能为空");
        }

        return (resolvedTenantId, resolvedTenantId.Value.ToString());
    }

    private static bool IsEmail(string email)
    {
        return Regex.IsMatch(email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
    }

    private static string NormalizePurpose(string purpose)
    {
        return string.IsNullOrWhiteSpace(purpose) ? "register" : purpose.Trim().ToLowerInvariant();
    }
}
