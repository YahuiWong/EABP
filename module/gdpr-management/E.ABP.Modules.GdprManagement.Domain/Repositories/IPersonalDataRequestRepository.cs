using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.GdprManagement.Domain.Entities;

namespace E.ABP.Modules.GdprManagement.Domain.Repositories;

public interface IPersonalDataRequestRepository : ISqlSugarRepository<PersonalDataRequestEntity, Guid>
{
    Task<PersonalDataRequestEntity?> GetActiveRequestByUserAsync(Guid userId);
    Task<bool> HasPendingOrProcessingRequestAsync(Guid userId);
}
