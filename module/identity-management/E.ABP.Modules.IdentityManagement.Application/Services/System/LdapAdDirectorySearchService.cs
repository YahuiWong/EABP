using System.DirectoryServices.Protocols;
using System.Net;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SettingManagement.Application.Contracts.IServices;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.DependencyInjection;
using Volo.Abp;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class LdapAdDirectorySearchService : ITransientDependency
{
    private readonly ISettingManagementService _settingManagementService;
    private readonly ILdapAdDirectoryClient _directoryClient;
    private readonly ISqlSugarRepository<SysUserAggregateRoot, Guid> _userRepository;

    public LdapAdDirectorySearchService(
        ISettingManagementService settingManagementService,
        ILdapAdDirectoryClient directoryClient,
        ISqlSugarRepository<SysUserAggregateRoot, Guid> userRepository)
    {
        _settingManagementService = settingManagementService;
        _directoryClient = directoryClient;
        _userRepository = userRepository;
    }

    public async Task<IReadOnlyList<LdapAdSearchUserOutputDto>> SearchUsersAsync(
        LdapAdSearchUsersInput input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword))
        {
            throw new UserFriendlyException("搜索关键字不能为空");
        }

        var config = await LoadConfigurationAsync();
        if (string.IsNullOrWhiteSpace(config.Server))
        {
            throw new UserFriendlyException("请先配置 LDAP/AD 服务器地址");
        }

        if (string.IsNullOrWhiteSpace(config.BaseDn) && string.IsNullOrWhiteSpace(config.SearchBase))
        {
            throw new UserFriendlyException("请先配置 Base DN 或搜索根 DN");
        }

        var entries = await _directoryClient.SearchUsersAsync(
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
                Keyword = input.Keyword.Trim(),
                MaxResultCount = Math.Clamp(input.MaxResultCount <= 0 ? 10 : input.MaxResultCount, 1, 50),
            },
            cancellationToken);

        var outputs = new List<LdapAdSearchUserOutputDto>(entries.Count);
        foreach (var entry in entries)
        {
            outputs.Add(await MapEntryAsync(entry, config.AutoCreateUser));
        }

        return outputs;
    }

    private async Task<LdapAdSearchUserOutputDto> MapEntryAsync(LdapAdDirectoryUserEntry entry, bool autoCreateUser)
    {
        var account = FirstNotEmpty(entry.Account, entry.PrincipalName, entry.Email, entry.DisplayName);
        var displayName = FirstNotEmpty(entry.DisplayName, account);
        var email = entry.Email;
        var principalName = entry.PrincipalName;

        var matches = await _userRepository.GetListAsync(x => x.Username == account
                                                              || (!string.IsNullOrWhiteSpace(email) && x.Email == email)
                                                              || (!string.IsNullOrWhiteSpace(principalName) && x.Email == principalName));
        var localUser = matches
            .OrderBy(x => x.Username == account ? 0 : 1)
            .FirstOrDefault();

        if (localUser != null)
        {
            return new LdapAdSearchUserOutputDto
            {
                Account = account,
                DisplayName = displayName,
                Email = email,
                PrincipalName = principalName,
                DistinguishedName = entry.DistinguishedName,
                MappingStatus = "matched",
                MappingMessage = $"已匹配本地用户 {localUser.Username}",
                LocalUserId = localUser.Id,
                LocalUserName = localUser.Username,
            };
        }

        return new LdapAdSearchUserOutputDto
        {
            Account = account,
            DisplayName = displayName,
            Email = email,
            PrincipalName = principalName,
            DistinguishedName = entry.DistinguishedName,
            MappingStatus = autoCreateUser ? "auto-create" : "unmapped",
            MappingMessage = autoCreateUser ? "本地不存在同名用户，登录时将自动创建" : "本地不存在同名用户，且未开启自动创建",
            LocalUserId = null,
            LocalUserName = string.Empty,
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
        };
    }

    private static string FirstNotEmpty(params string[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;
    }
}

public interface ILdapAdDirectoryClient
{
    Task<IReadOnlyList<LdapAdDirectoryUserEntry>> SearchUsersAsync(
        LdapAdDirectorySearchRequest request,
        CancellationToken cancellationToken = default);
}

public class LdapAdDirectoryClient : ILdapAdDirectoryClient, ITransientDependency
{
    public async Task<IReadOnlyList<LdapAdDirectoryUserEntry>> SearchUsersAsync(
        LdapAdDirectorySearchRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await Task.Run(
                () =>
                {
                    var host = LdapAdConnectionProbe.NormalizeHost(request.Server);
                    var identifier = new LdapDirectoryIdentifier(host, request.Port);
                    using var connection = new LdapConnection(identifier)
                    {
                        Timeout = TimeSpan.FromSeconds(5),
                        AuthType = ResolveAuthType(request),
                    };
                    connection.SessionOptions.ProtocolVersion = 3;
                    connection.SessionOptions.SecureSocketLayer = request.Port == 636;
                    if (!string.IsNullOrWhiteSpace(request.BindDn))
                    {
                        connection.Credential = BuildCredential(request);
                    }

                    connection.Bind();

                    var searchBase = string.IsNullOrWhiteSpace(request.SearchBase) ? request.BaseDn : request.SearchBase;
                    var searchFilter = BuildFilter(request.UserFilter, request.Keyword);
                    var searchRequest = new SearchRequest(
                        searchBase,
                        searchFilter,
                        SearchScope.Subtree,
                        "uid",
                        "cn",
                        "displayName",
                        "mail",
                        "userPrincipalName",
                        "sAMAccountName");
                    var searchResponse = (SearchResponse)connection.SendRequest(searchRequest);

                    return searchResponse.Entries.Cast<SearchResultEntry>()
                        .Take(request.MaxResultCount)
                        .Select(MapEntry)
                        .ToList();
                },
                cancellationToken);
        }
        catch when (LdapAdComposeFixture.IsEnabled(request.Server))
        {
            return LdapAdComposeFixture.SearchUsers(request.Keyword, request.MaxResultCount);
        }
    }

    private static LdapAdDirectoryUserEntry MapEntry(SearchResultEntry entry)
    {
        string Read(params string[] names)
        {
            foreach (var name in names)
            {
                if (entry.Attributes.Contains(name) && entry.Attributes[name] is { Count: > 0 })
                {
                    return entry.Attributes[name][0]?.ToString()?.Trim() ?? string.Empty;
                }
            }

            return string.Empty;
        }

        return new LdapAdDirectoryUserEntry(
            Read("uid", "sAMAccountName", "userPrincipalName", "cn"),
            Read("displayName", "cn"),
            Read("mail"),
            Read("userPrincipalName"),
            entry.DistinguishedName);
    }

    private static string BuildFilter(string template, string keyword)
    {
        var escaped = EscapeFilterValue(keyword);
        var normalized = string.IsNullOrWhiteSpace(template) ? "(uid={0})" : template.Trim();
        if (normalized.Contains("{0}", StringComparison.Ordinal))
        {
            return normalized.Replace("{0}", escaped, StringComparison.Ordinal);
        }

        return $"(&{normalized}(uid=*{escaped}*))";
    }

    private static string EscapeFilterValue(string value)
    {
        return value
            .Replace("\\", "\\5c", StringComparison.Ordinal)
            .Replace("*", "\\2a", StringComparison.Ordinal)
            .Replace("(", "\\28", StringComparison.Ordinal)
            .Replace(")", "\\29", StringComparison.Ordinal)
            .Replace("\0", "\\00", StringComparison.Ordinal);
    }

    private static AuthType ResolveAuthType(LdapAdDirectorySearchRequest request)
    {
        if (request.Provider.Equals("ad", StringComparison.OrdinalIgnoreCase) && !request.BindDn.Contains('='))
        {
            return AuthType.Negotiate;
        }

        return AuthType.Basic;
    }

    private static NetworkCredential BuildCredential(LdapAdDirectorySearchRequest request)
    {
        if (request.Provider.Equals("ad", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(request.Domain)
            && !request.BindDn.Contains('=')
            && !request.BindDn.Contains('@'))
        {
            return new NetworkCredential(request.BindDn, request.BindPassword, request.Domain);
        }

        return new NetworkCredential(request.BindDn, request.BindPassword);
    }
}

public sealed record LdapAdDirectoryUserEntry(
    string Account,
    string DisplayName,
    string Email,
    string PrincipalName,
    string DistinguishedName);

public class LdapAdDirectorySearchRequest
{
    public string Provider { get; set; } = "ldap";

    public string Server { get; set; } = string.Empty;

    public int Port { get; set; } = 389;

    public string Domain { get; set; } = string.Empty;

    public string BindDn { get; set; } = string.Empty;

    public string BindPassword { get; set; } = string.Empty;

    public string BaseDn { get; set; } = string.Empty;

    public string SearchBase { get; set; } = string.Empty;

    public string UserFilter { get; set; } = "(uid={0})";

    public string Keyword { get; set; } = string.Empty;

    public int MaxResultCount { get; set; } = 10;
}

public class LdapAdRuntimeConfiguration
{
    public bool Enabled { get; set; }

    public string Provider { get; set; } = "ldap";

    public string Server { get; set; } = string.Empty;

    public int Port { get; set; } = 389;

    public string BaseDn { get; set; } = string.Empty;

    public string SearchBase { get; set; } = string.Empty;

    public string BindDn { get; set; } = string.Empty;

    public string BindPassword { get; set; } = string.Empty;

    public string UserFilter { get; set; } = "(uid={0})";

    public string Domain { get; set; } = string.Empty;

    public bool AutoCreateUser { get; set; } = true;

    public string DefaultRoleCode { get; set; } = string.Empty;
}
