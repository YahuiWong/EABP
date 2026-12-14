using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SagaManagement.SqlSugarCore.Stores;

public class SqlSugarSagaStateStore : ISagaStateStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarSagaStateStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SagaInstance?> FindAsync(Guid sagaId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SqlSugarClient.Queryable<SagaInstance>()
            .FirstAsync(x => x.SagaId == sagaId);
    }

    public async Task UpsertAsync(SagaInstance instance, CancellationToken cancellationToken = default)
    {
        Normalize(instance);
        var existing = await _dbContext.SqlSugarClient.Queryable<SagaInstance>()
            .FirstAsync(x => x.SagaId == instance.SagaId);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(instance).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(instance).ExecuteCommandAsync();
    }

    public async Task<IReadOnlyList<SagaInstance>> GetLatestAsync(int maxResultCount = 20, CancellationToken cancellationToken = default)
    {
        var size = Math.Clamp(maxResultCount, 1, 200);
        return await _dbContext.SqlSugarClient.Queryable<SagaInstance>()
            .OrderBy(x => x.LastModificationTime, OrderByType.Desc)
            .Take(size)
            .ToListAsync();
    }

    private static void Normalize(SagaInstance instance)
    {
        instance.OrderNumber = instance.OrderNumber.Trim();
        instance.ProductCode = instance.ProductCode.Trim();
        instance.LastModificationTime = DateTime.UtcNow;
        instance.CreationTime = instance.CreationTime == default ? DateTime.UtcNow : instance.CreationTime;
    }
}
