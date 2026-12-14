using System.Linq.Expressions;
using E.ABP.Framework.Core.Helper;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.Extensions.Options;
using Nito.AsyncEx;
using SqlSugar;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace E.ABP.Framework.SqlSugarCore.Repositories;

public class SqlSugarObjectRepository<TEntity> : IRepository<TEntity> where TEntity : class, IEntity, new()
{
    private readonly ISugarDbContextProvider<ISqlSugarDbContext> _sugarDbContextProvider;
    private readonly string? _resolvedConnectionStringName;

    public SqlSugarObjectRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> sugarDbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null)
    {
        _sugarDbContextProvider = sugarDbContextProvider;
        _resolvedConnectionStringName = EntityConnectionNameResolver.Resolve(
            typeof(TEntity),
            dbConnOptions?.Value ?? new DbConnOptions());
    }

    public ISqlSugarClient _Db => AsyncContext.Run(GetDbContextAsync);

    public virtual async Task<ISqlSugarClient> GetDbContextAsync()
    {
        var dbContext = await _sugarDbContextProvider.GetDbContextAsync();
        return dbContext.GetConnectionClient(_resolvedConnectionStringName);
    }

    public IAsyncQueryableExecuter AsyncExecuter => new AsyncQueryableExecuter([]);

    public bool? IsChangeTrackingEnabled => false;

    public virtual async Task DeleteAsync(Expression<Func<TEntity, bool>> predicate, bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)))
        {
            var entities = await _Db.Queryable<TEntity>().Where(predicate).ToListAsync();
            if (entities.Count == 0)
            {
                return;
            }

            foreach (var entity in entities)
            {
                ReflexHelper.SetModelValue(nameof(ISoftDelete.IsDeleted), true, entity);
            }

            await _Db.Updateable(entities).ExecuteCommandAsync();
            return;
        }

        await _Db.Deleteable<TEntity>().Where(predicate).ExecuteCommandAsync();
    }

    public virtual async Task DeleteAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)))
        {
            ReflexHelper.SetModelValue(nameof(ISoftDelete.IsDeleted), true, entity);
            await _Db.Updateable(entity).ExecuteCommandAsync();
            return;
        }

        await _Db.Deleteable(entity).ExecuteCommandAsync();
    }

    public virtual Task DeleteDirectAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return _Db.Deleteable<TEntity>().Where(predicate).ExecuteCommandAsync();
    }

    public virtual async Task DeleteManyAsync(IEnumerable<TEntity> entities, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        var entityList = entities?.ToList() ?? [];
        if (entityList.Count == 0)
        {
            return;
        }

        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)))
        {
            foreach (var entity in entityList)
            {
                ReflexHelper.SetModelValue(nameof(ISoftDelete.IsDeleted), true, entity);
            }

            await _Db.Updateable(entityList).ExecuteCommandAsync();
            return;
        }

        await _Db.Deleteable(entityList).ExecuteCommandAsync();
    }

    public virtual async Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        return await _Db.Queryable<TEntity>().Where(predicate).FirstAsync();
    }

    public virtual async Task<TEntity> GetAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(predicate, includeDetails, cancellationToken);
        if (entity is null)
        {
            throw new EntityNotFoundException(typeof(TEntity));
        }

        return entity;
    }

    public virtual async Task<long> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return await _Db.Queryable<TEntity>().CountAsync(x => true);
    }

    public virtual Task<List<TEntity>> GetListAsync(Expression<Func<TEntity, bool>> predicate, bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return _Db.Queryable<TEntity>().Where(predicate).ToListAsync();
    }

    public virtual Task<List<TEntity>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        return _Db.Queryable<TEntity>().ToListAsync();
    }

    public virtual Task<List<TEntity>> GetPagedListAsync(int skipCount, int maxResultCount, string sorting,
        bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var query = _Db.Queryable<TEntity>();
        if (!string.IsNullOrWhiteSpace(sorting))
        {
            query = query.OrderBy(sorting);
        }

        return query.Skip(skipCount).Take(maxResultCount).ToListAsync();
    }

    public virtual Task<IQueryable<TEntity>> GetQueryableAsync()
    {
        return Task.FromResult(_Db.Queryable<TEntity>().ToList().AsQueryable());
    }

    public virtual async Task<TEntity> InsertAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        await _Db.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public virtual async Task InsertManyAsync(IEnumerable<TEntity> entities, bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var entityList = entities?.ToList() ?? [];
        if (entityList.Count == 0)
        {
            return;
        }

        await _Db.Insertable(entityList).ExecuteCommandAsync();
    }

    public virtual async Task<TEntity> UpdateAsync(TEntity entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        await _Db.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public virtual async Task UpdateManyAsync(IEnumerable<TEntity> entities, bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var entityList = entities?.ToList() ?? [];
        if (entityList.Count == 0)
        {
            return;
        }

        await _Db.Updateable(entityList).ExecuteCommandAsync();
    }

    public virtual IQueryable<TEntity> WithDetails()
    {
        return _Db.Queryable<TEntity>().ToList().AsQueryable();
    }

    public virtual IQueryable<TEntity> WithDetails(params Expression<Func<TEntity, object>>[] propertySelectors)
    {
        var query = _Db.Queryable<TEntity>();
        foreach (var selector in propertySelectors ?? [])
        {
            query = query.Includes(selector);
        }

        return query.ToList().AsQueryable();
    }

    public virtual Task<IQueryable<TEntity>> WithDetailsAsync()
    {
        return Task.FromResult(WithDetails());
    }

    public virtual Task<IQueryable<TEntity>> WithDetailsAsync(params Expression<Func<TEntity, object>>[] propertySelectors)
    {
        return Task.FromResult(WithDetails(propertySelectors));
    }
}

public class SqlSugarObjectRepository<TEntity, TKey> : SqlSugarObjectRepository<TEntity>, IRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>, new()
{
    public SqlSugarObjectRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> sugarDbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null)
        : base(sugarDbContextProvider, dbConnOptions)
    {
    }

    public virtual async Task DeleteAsync(TKey id, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, includeDetails: false, cancellationToken);
        if (entity is null)
        {
            return;
        }

        await DeleteAsync(entity, autoSave, cancellationToken);
    }

    public virtual async Task DeleteManyAsync(IEnumerable<TKey> ids, bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        foreach (var id in ids)
        {
            await DeleteAsync(id, autoSave, cancellationToken);
        }
    }

    public virtual async Task<TEntity?> FindAsync(TKey id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        return await _Db.Queryable<TEntity>().InSingleAsync(id);
    }

    public virtual async Task<TEntity> GetAsync(TKey id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, includeDetails, cancellationToken);
        if (entity is null)
        {
            throw new EntityNotFoundException(typeof(TEntity), id);
        }

        return entity;
    }
}
