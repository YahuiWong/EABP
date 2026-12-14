using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.GdprManagement.Domain.Entities;

namespace E.ABP.Modules.GdprManagement.Domain.Repositories;

public interface IUserConsentRepository : ISqlSugarRepository<UserConsentEntity, Guid>
{
}
