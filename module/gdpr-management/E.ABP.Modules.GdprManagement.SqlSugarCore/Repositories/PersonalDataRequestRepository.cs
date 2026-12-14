using SqlSugar;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.SqlSugarCore.Repositories;

public class PersonalDataRequestRepository : SqlSugarRepository<PersonalDataRequestEntity, Guid>,
    IPersonalDataRequestRepository, ITransientDependency
{
    public PersonalDataRequestRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> dbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null)
        : base(dbContextProvider, dbConnOptions)
    {
    }

    public async Task<PersonalDataRequestEntity?> GetActiveRequestByUserAsync(Guid userId)
    {
        var client = await GetDbContextAsync();
        return await client.Queryable<PersonalDataRequestEntity>()
            .Where(r => r.UserId == userId &&
                        (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Processing))
            .OrderByDescending(r => r.RequestedTime)
            .FirstAsync();
    }

    public async Task<bool> HasPendingOrProcessingRequestAsync(Guid userId)
    {
        var client = await GetDbContextAsync();
        return await client.Queryable<PersonalDataRequestEntity>()
            .AnyAsync(r => r.UserId == userId &&
                (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Processing));
    }
}
