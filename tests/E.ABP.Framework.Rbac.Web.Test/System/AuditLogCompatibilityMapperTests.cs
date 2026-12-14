using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LoginLog;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OperLog;
using E.ABP.Framework.Rbac.Application.Services.Audit;
using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AuditLogCompatibilityMapperTests
{
    [Fact]
    public void ToAuditEventDto_Should_Map_OperationLog()
    {
        var source = new OperationLogGetListOutputDto
        {
            Id = Guid.NewGuid(),
            Title = "删除用户",
            OperUser = "admin",
            OperIp = "127.0.0.1",
            RequestMethod = "DELETE",
            Method = "/api/user/1",
            RequestParam = "{\"id\":1}",
            RequestResult = "ok",
            CreationTime = DateTime.UtcNow
        };

        var result = AuditLogCompatibilityMapper.ToAuditEventDto(source);

        result.EventType.ShouldBe(AuditEventType.Operation);
        result.Action.ShouldBe("删除用户");
        result.UserName.ShouldBe("admin");
        result.ClientIp.ShouldBe("127.0.0.1");
    }

    [Fact]
    public void ToAuditEventDto_Should_Map_LoginLog_And_Infer_Failure()
    {
        var source = new LoginLogGetListOutputDto
        {
            Id = Guid.NewGuid(),
            LoginUser = "sampleuser",
            LoginIp = "10.1.1.3",
            LogMsg = "登录失败",
            CreationTime = DateTime.UtcNow
        };

        var result = AuditLogCompatibilityMapper.ToAuditEventDto(source);

        result.EventType.ShouldBe(AuditEventType.Login);
        result.Action.ShouldBe("login");
        result.IsSuccess.ShouldBeFalse();
        result.Severity.ShouldBe(AuditSeverity.Warning);
    }
}
