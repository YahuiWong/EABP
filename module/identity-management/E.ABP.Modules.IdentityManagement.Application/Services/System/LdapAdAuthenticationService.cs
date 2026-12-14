using System.Text.RegularExpressions;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class LdapAdAuthenticationService : ILdapAdAuthenticationService, ITransientDependency
{
    private readonly ISettingManagementService _settingManagementService;
    private readonly ILdapAdDirectoryClient _directoryClient;
    private readonly ILdapAdBindValidator _bindValidator;
    private readonly ISqlSugarRepository<SysUserAggregateRoot, Guid> _userRepository;

    public LdapAdAuthenticationService(
        ISettingManagementService settingManagementService,
        ILdapAdDirectoryClient directoryClient,
        ILdapAdBindValidator bindValidator,
        ISqlSugarRepository<SysUserAggregateRoot, Guid> userRepository)
    {
        _settingManagementService = settingManagementService;
        _directoryClient = directoryClient;
        _bindValidator = bindValidator;
        _userRepository = userRepository;
    }

    public async Task<LdapAdAuthenticationResultDto?> TryAuthenticateAsync(
        string account,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var config = await LoadConfigurationAsync();
        if (!config.Enabled
            || string.IsNullOrWhiteSpace(config.Server)
            || (string.IsNullOrWhiteSpace(config.BaseDn) && string.IsNullOrWhiteSpace(config.SearchBase)))
        {
            return null;
        }

        IReadOnlyList<LdapAdDirectoryUserEntry> entries;
        try
        {
            entries = await _directoryClient.SearchUsersAsync(
                new LdapAdDirectorySearchRequest
                {
                    Provider = config.Provider,
                    Server = config.Server,
                    Port = config.Port,
                    Domain = config.Domain,
                    BindDn = config.BindDn,
                    BindPassword = config.BindPassword,
                    BaseDn = config.BaseDn,
                    SearchBase = config.SearchBase,
                    UserFilter = config.UserFilter,
                    Keyword = account.Trim(),
                    MaxResultCount = 5,
                },
                cancellationToken);
        }
        catch
        {
            return null;
        }

        var entry = ResolveDirectoryEntry(entries, account);
        if (entry is null)
        {
            return null;
        }

        var localUserNameCandidate = ResolveLocalUserName(entry);
        if (string.IsNullOrWhiteSpace(localUserNameCandidate))
        {
            return null;
        }

        var bindIdentity = ResolveBindIdentity(config.Provider, config.Domain, entry);
        if (string.IsNullOrWhiteSpace(bindIdentity))
        {
            return null;
        }

        var bindResult = await _bindValidator.ValidateAsync(
            new LdapAdBindValidationRequest
            {
                Provider = config.Provider,
                Host = LdapAdConnectionProbe.NormalizeHost(config.Server),
                Port = config.Port,
                Domain = config.Domain,
                BindDn = bindIdentity,
                BindPassword = password
            },
            cancellationToken);

        if (!bindResult.IsValidated)
        {
            return null;
        }

        var localUser = await FindLocalUserAsync(localUserNameCandidate, entry.Email, entry.PrincipalName);

        return new LdapAdAuthenticationResultDto
        {
            Account = FirstNotEmpty(entry.Account, entry.PrincipalName, entry.Email, localUserNameCandidate),
            LocalUserNameCandidate = localUserNameCandidate,
            DisplayName = FirstNotEmpty(entry.DisplayName, localUserNameCandidate),
            Email = entry.Email,
            PrincipalName = entry.PrincipalName,
            DistinguishedName = entry.DistinguishedName,
            AutoCreateUser = config.AutoCreateUser,
            DefaultRoleCode = config.DefaultRoleCode,
            LocalUserId = localUser?.Id,
            LocalUserName = localUser?.Username ?? string.Empty,
        };
    }

    private async Task<LdapAdRuntimeConfiguration> LoadConfigurationAsync()
    {
        async Task<string> ReadAsync(string key, string fallback = "")
        {
            var value = await _settingManagementService.GetByKeyAsync(key, SettingScope.Global, null);
            return value?.SettingValue ?? fallback;
        }

        return new LdapAdRuntimeConfiguration
        {
            Enabled = bool.TryParse(await ReadAsync(LdapAdSettingConst.EnabledKey, "false"), out var enabled) && enabled,
            Provider = await ReadAsync(LdapAdSettingConst.ProviderKey, "ldap"),
            Server = await ReadAsync(LdapAdSettingConst.ServerKey),
            Port = int.TryParse(await ReadAsync(LdapAdSettingConst.PortKey, "389"), out var port) ? port : 389,
            BaseDn = await ReadAsync(LdapAdSettingConst.BaseDnKey),
            SearchBase = await ReadAsync(LdapAdSettingConst.SearchBaseKey),
            BindDn = await ReadAsync(LdapAdSettingConst.BindDnKey),
            BindPassword = await ReadAsync(LdapAdSettingConst.BindPasswordKey),
            UserFilter = await ReadAsync(LdapAdSettingConst.UserFilterKey, "(uid={0})"),
            Domain = await ReadAsync(LdapAdSettingConst.DomainKey),
            AutoCreateUser = bool.TryParse(await ReadAsync(LdapAdSettingConst.AutoCreateUserKey, "true"), out var autoCreateUser)
                && autoCreateUser,
            DefaultRoleCode = await ReadAsync(LdapAdSettingConst.DefaultRoleCodeKey),
        };
    }

    private async Task<SysUserAggregateRoot?> FindLocalUserAsync(
        string localUserNameCandidate,
        string email,
        string principalName)
    {
        var matches = await _userRepository.GetListAsync(x =>
            x.Username == localUserNameCandidate
            || (!string.IsNullOrWhiteSpace(email) && x.Email == email)
            || (!string.IsNullOrWhiteSpace(principalName) && x.Email == principalName));

        return matches
            .OrderBy(x => x.Username == localUserNameCandidate ? 0 : 1)
            .FirstOrDefault();
    }

    private static LdapAdDirectoryUserEntry? ResolveDirectoryEntry(
        IReadOnlyList<LdapAdDirectoryUserEntry> entries,
        string account)
    {
        var normalizedAccount = account.Trim();
        return entries.FirstOrDefault(entry =>
                   string.Equals(entry.Account, normalizedAccount, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(entry.PrincipalName, normalizedAccount, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(entry.Email, normalizedAccount, StringComparison.OrdinalIgnoreCase))
               ?? entries.FirstOrDefault();
    }

    private static string ResolveLocalUserName(LdapAdDirectoryUserEntry entry)
    {
        foreach (var candidate in new[]
                 {
                     entry.Account,
                     ExtractLocalPart(entry.PrincipalName),
                     ExtractLocalPart(entry.Email),
                     entry.DisplayName
                 })
        {
            var normalized = NormalizeUserName(candidate);
            if (normalized.Length >= 2)
            {
                return normalized;
            }
        }

        return string.Empty;
    }

    private static string ResolveBindIdentity(
        string provider,
        string domain,
        LdapAdDirectoryUserEntry entry)
    {
        if (provider.Equals("ad", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(entry.PrincipalName))
            {
                return entry.PrincipalName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(domain) && !string.IsNullOrWhiteSpace(entry.Account))
            {
                return $"{entry.Account.Trim()}@{domain.Trim()}";
            }

            return entry.Account.Trim();
        }

        return FirstNotEmpty(entry.DistinguishedName, entry.PrincipalName, entry.Account);
    }

    private static string NormalizeUserName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim();
        var atIndex = normalized.IndexOf('@');
        if (atIndex > 0)
        {
            normalized = normalized[..atIndex];
        }

        normalized = Regex.Replace(normalized, "[^A-Za-z0-9_]", "_");
        normalized = normalized.Trim('_');

        return normalized.Length > 32 ? normalized[..32] : normalized;
    }

    private static string ExtractLocalPart(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        var atIndex = trimmed.IndexOf('@');
        return atIndex > 0 ? trimmed[..atIndex] : trimmed;
    }

    private static string FirstNotEmpty(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;
    }
}
