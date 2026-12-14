using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class LoginLogPersistenceTests : EABPrameworkRbacTestWebBase
{
    private readonly IAccountService _accountService;
    private readonly ISqlSugarRepository<SysLoginLogAggregateRoot, Guid> _loginLogRepository;

    public LoginLogPersistenceTests()
    {
        _accountService = GetRequiredService<IAccountService>();
        _loginLogRepository = GetRequiredService<ISqlSugarRepository<SysLoginLogAggregateRoot, Guid>>();
    }

    [Fact]
    public async Task Login_Should_Persist_LoginLog_Record()
    {
        var userName = $"LoginLog_{Guid.NewGuid():N}".Substring(0, 24);
        var phone = long.Parse($"18{Random.Shared.NextInt64(100000000, 999999999)}");

        await _accountService.PostRegisterAsync(new RegisterDto
        {
            UserName = userName,
            Password = "123456",
            Phone = phone
        });

        await _accountService.PostLoginAsync(new LoginInputVo
        {
            UserName = userName,
            Password = "123456"
        });

        var loginLog = await _loginLogRepository._DbQueryable
            .OrderByDescending(x => x.CreationTime)
            .FirstAsync(x => x.LoginUser == userName);

        loginLog.ShouldNotBeNull();
        loginLog.CreatorId.ShouldNotBeNull();
        loginLog.LogMsg.ShouldContain("登录系统");
        loginLog.LoginIp.ShouldNotBeNullOrWhiteSpace();
    }
}
