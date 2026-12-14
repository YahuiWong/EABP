using E.ABP.Modules.ReportManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.ReportManagement.Application.Contracts.IServices;

public interface IReportManagementService : IApplicationService, IRemoteService
{
    Task<ReportDefinitionDto> UpsertAsync(UpsertReportDefinitionInput input);

    Task<IReadOnlyList<ReportDefinitionDto>> GetListAsync();

    Task DeleteAsync(string key);
}
