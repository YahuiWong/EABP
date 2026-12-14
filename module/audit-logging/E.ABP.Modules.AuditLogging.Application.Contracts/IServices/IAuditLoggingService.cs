using E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.AuditLogging.Application.Contracts.IServices;

public interface IAuditLoggingService : IApplicationService, IRemoteService
{
    Task RecordAsync(CreateAuditEventInput input);

    Task<PagedResultDto<AuditEventDto>> GetListAsync(AuditQueryInput input);
}
