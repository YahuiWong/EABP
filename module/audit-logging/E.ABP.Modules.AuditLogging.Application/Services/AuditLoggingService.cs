using E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;
using E.ABP.Modules.AuditLogging.Application.Contracts.IServices;
using E.ABP.Modules.AuditLogging.Domain.Models;
using E.ABP.Modules.AuditLogging.Domain.Repositories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.AuditLogging.Application.Services;

public class AuditLoggingService : ApplicationService, IAuditLoggingService
{
    private readonly IAuditEventStore _auditEventStore;

    public AuditLoggingService(IAuditEventStore auditEventStore)
    {
        _auditEventStore = auditEventStore;
    }

    public Task RecordAsync(CreateAuditEventInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Action))
        {
            throw new UserFriendlyException("Audit action cannot be empty.");
        }

        return _auditEventStore.AppendAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = input.EventType,
            Severity = input.Severity,
            Action = input.Action,
            UserName = input.UserName,
            UserId = input.UserId,
            TenantId = input.TenantId,
            ClientIp = input.ClientIp,
            ClientLocation = input.ClientLocation,
            UserAgent = input.UserAgent,
            RequestMethod = input.RequestMethod,
            RequestPath = input.RequestPath,
            Payload = input.Payload,
            Result = input.Result,
            IsSuccess = input.IsSuccess,
            CreationTime = input.CreationTime ?? DateTime.UtcNow
        });
    }

    public async Task<PagedResultDto<AuditEventDto>> GetListAsync(AuditQueryInput input)
    {
        var maxResultCount = input.MaxResultCount <= 0 ? 20 : input.MaxResultCount;
        var skipCount = Math.Max(0, input.SkipCount);

        var query = new AuditEventQuery
        {
            EventType = input.EventType,
            UserName = input.UserName,
            ClientIp = input.ClientIp,
            TenantId = input.TenantId,
            StartTime = input.StartTime,
            EndTime = input.EndTime,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        };

        var result = await _auditEventStore.QueryAsync(query);
        var output = result.Items.Select(MapToDto).ToList();
        return new PagedResultDto<AuditEventDto>(result.TotalCount, output);
    }

    private static AuditEventDto MapToDto(AuditEvent entity)
    {
        return new AuditEventDto
        {
            Id = entity.Id,
            EventType = entity.EventType,
            Severity = entity.Severity,
            Action = entity.Action,
            UserName = entity.UserName,
            UserId = entity.UserId,
            TenantId = entity.TenantId,
            ClientIp = entity.ClientIp,
            ClientLocation = entity.ClientLocation,
            UserAgent = entity.UserAgent,
            RequestMethod = entity.RequestMethod,
            RequestPath = entity.RequestPath,
            Payload = entity.Payload,
            Result = entity.Result,
            IsSuccess = entity.IsSuccess,
            CreationTime = entity.CreationTime
        };
    }
}
