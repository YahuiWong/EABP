using E.ABP.Modules.ReportManagement.Domain.Models;

namespace E.ABP.Modules.ReportManagement.Domain.Repositories;

public interface IReportDefinitionStore
{
    Task UpsertAsync(ReportDefinition entity);

    Task<ReportDefinition?> FindAsync(string key);

    Task<IReadOnlyList<ReportDefinition>> GetListAsync();

    Task DeleteAsync(string key);
}
