using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Modules.GdprManagement.Domain.Entities;
using E.ABP.Modules.GdprManagement.Domain.Repositories;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.SqlSugarCore.Repositories;

public class RetentionPolicyRepository : SqlSugarRepository<DataRetentionPolicyEntity, Guid>,
    IRetentionPolicyRepository, ITransientDependency
{
    public RetentionPolicyRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> dbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null)
        : base(dbContextProvider, dbConnOptions)
    {
    }
}
