using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class LdapAdManagementService : ApplicationService, ILdapAdManagementService
{
    private readonly LdapAdConnectionProbe _probe;
    private readonly LdapAdDirectorySearchService _directorySearchService;

    public LdapAdManagementService(
        LdapAdConnectionProbe probe,
        LdapAdDirectorySearchService directorySearchService)
    {
        _probe = probe;
        _directorySearchService = directorySearchService;
    }

    [HttpPost]
    [Route("ldap-ad/test-connection")]
    public async Task<LdapAdTestConnectionOutputDto> TestConnectionAsync([FromBody] LdapAdTestConnectionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Server))
        {
            throw new UserFriendlyException("服务器地址不能为空");
        }

        if (input.Port is < 1 or > 65535)
        {
            throw new UserFriendlyException("端口范围必须在 1 到 65535 之间");
        }

        var result = await _probe.ProbeAsync(new LdapAdConnectionProbeRequest
        {
            Provider = input.Provider,
            Server = input.Server,
            Port = input.Port,
            Domain = input.Domain,
            BindDn = input.BindDn,
            BindPassword = input.BindPassword
        });
        return new LdapAdTestConnectionOutputDto
        {
            IsReachable = result.IsReachable,
            IsBindValidated = result.IsBindValidated,
            ResolvedHost = result.ResolvedHost,
            Port = result.Port,
            LatencyMs = result.LatencyMs,
            Message = result.Message
        };
    }

    [HttpPost]
    [Route("ldap-ad/search-users")]
    public async Task<IReadOnlyList<LdapAdSearchUserOutputDto>> SearchUsersAsync([FromBody] LdapAdSearchUsersInput input)
    {
        return await _directorySearchService.SearchUsersAsync(input);
    }
}
