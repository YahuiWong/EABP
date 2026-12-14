using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LoginLog;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OperLog;
using E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;
using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Application.Services.Audit;

public static class AuditLogCompatibilityMapper
{
    public static AuditEventDto ToAuditEventDto(OperationLogGetListOutputDto source)
    {
        return new AuditEventDto
        {
            Id = source.Id,
            EventType = AuditEventType.Operation,
            Severity = AuditSeverity.Info,
            Action = source.Title ?? source.Method ?? "operation",
            UserName = source.OperUser,
            ClientIp = source.OperIp,
            ClientLocation = source.OperLocation,
            RequestMethod = source.RequestMethod,
            RequestPath = source.Method,
            Payload = source.RequestParam,
            Result = source.RequestResult,
            IsSuccess = true,
            CreationTime = source.CreationTime
        };
    }

    public static AuditEventDto ToAuditEventDto(LoginLogGetListOutputDto source)
    {
        return new AuditEventDto
        {
            Id = source.Id,
            EventType = AuditEventType.Login,
            Severity = InferLoginSeverity(source.LogMsg),
            Action = "login",
            UserName = source.LoginUser,
            UserId = source.CreatorId,
            ClientIp = source.LoginIp,
            ClientLocation = source.LoginLocation,
            UserAgent = source.Browser,
            Payload = source.Os,
            Result = source.LogMsg,
            IsSuccess = InferLoginSuccess(source.LogMsg),
            CreationTime = source.CreationTime
        };
    }

    private static bool InferLoginSuccess(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return true;
        }

        return !message.Contains("失败", StringComparison.OrdinalIgnoreCase) &&
               !message.Contains("fail", StringComparison.OrdinalIgnoreCase);
    }

    private static AuditSeverity InferLoginSeverity(string? message)
    {
        return InferLoginSuccess(message) ? AuditSeverity.Info : AuditSeverity.Warning;
    }
}
