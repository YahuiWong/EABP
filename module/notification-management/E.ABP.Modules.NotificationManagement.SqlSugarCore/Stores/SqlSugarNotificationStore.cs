using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.NotificationManagement.Domain.Models;
using E.ABP.Modules.NotificationManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.NotificationManagement.SqlSugarCore.Stores;

public class SqlSugarNotificationStore : INotificationStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarNotificationStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(NotificationMessage message)
    {
        Normalize(message);
        var existing = await _dbContext.SqlSugarClient.Queryable<NotificationMessage>()
            .FirstAsync(x => x.Id == message.Id);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(message).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(message).ExecuteCommandAsync();
    }

    public async Task<NotificationMessage?> FindAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<NotificationMessage>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<IReadOnlyList<NotificationMessage>> GetListAsync(string? keyword, bool? isPublished, Guid? tenantId, string? targetScope = null)
    {
        return await _dbContext.SqlSugarClient.Queryable<NotificationMessage>()
            .WhereIF(!string.IsNullOrWhiteSpace(keyword),
                x => x.Title.Contains(keyword!.Trim()) || x.Content.Contains(keyword!.Trim()))
            .WhereIF(isPublished.HasValue, x => x.IsPublished == isPublished!.Value)
            .WhereIF(tenantId.HasValue, x => x.TenantId == tenantId!.Value)
            .WhereIF(!tenantId.HasValue, x => x.TenantId == null)
            .WhereIF(!string.IsNullOrWhiteSpace(targetScope), x => x.TargetScope == targetScope!.Trim())
            .OrderBy(x => x.PublishedTime, OrderByType.Desc)
            .OrderBy(x => x.LastModificationTime, OrderByType.Desc)
            .ToListAsync();
    }

    public Task<IReadOnlyList<NotificationMessage>> GetPublishedListAsync(string? keyword, Guid? tenantId)
    {
        return GetListAsync(keyword, true, tenantId);
    }

    public async Task<IDictionary<Guid, NotificationUserState>> GetUserStatesAsync(IReadOnlyCollection<Guid> notificationIds, Guid userId)
    {
        if (notificationIds.Count == 0)
        {
            return new Dictionary<Guid, NotificationUserState>();
        }

        var states = await _dbContext.SqlSugarClient.Queryable<NotificationUserState>()
            .Where(x => x.UserId == userId && notificationIds.Contains(x.NotificationId))
            .ToListAsync();

        return states.ToDictionary(x => x.NotificationId, x => x);
    }

    public async Task<NotificationUserState?> FindUserStateAsync(Guid notificationId, Guid userId)
    {
        return await _dbContext.SqlSugarClient.Queryable<NotificationUserState>()
            .FirstAsync(x => x.NotificationId == notificationId && x.UserId == userId);
    }

    public async Task MarkUserStateAsync(Guid notificationId, Guid userId, bool isRead)
    {
        var existing = await FindUserStateAsync(notificationId, userId);
        if (existing is null)
        {
            existing = new NotificationUserState
            {
                Id = Guid.NewGuid(),
                NotificationId = notificationId,
                UserId = userId,
                CreationTime = DateTime.UtcNow
            };

            existing.IsRead = isRead;
            existing.ReadTime = isRead ? DateTime.UtcNow : null;
            existing.LastModificationTime = DateTime.UtcNow;
            await _dbContext.SqlSugarClient.Insertable(existing).ExecuteCommandAsync();
            return;
        }

        existing.IsRead = isRead;
        existing.ReadTime = isRead ? DateTime.UtcNow : null;
        existing.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(existing).ExecuteCommandAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await _dbContext.SqlSugarClient.Deleteable<NotificationUserState>()
            .Where(x => x.NotificationId == id)
            .ExecuteCommandAsync();
        await _dbContext.SqlSugarClient.Deleteable<NotificationMessage>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private static void Normalize(NotificationMessage message)
    {
        message.Title = message.Title.Trim();
        message.Content = message.Content.Trim();
        message.Type = string.IsNullOrWhiteSpace(message.Type) ? "System" : message.Type.Trim();
        message.TargetScope = string.IsNullOrWhiteSpace(message.TargetScope) ? "All" : message.TargetScope.Trim();
        message.TargetUserIds = NormalizeCsv(message.TargetUserIds);
        message.TargetRoleNames = NormalizeCsv(message.TargetRoleNames);
        if (message.CreationTime == default)
        {
            message.CreationTime = DateTime.UtcNow;
        }

        message.LastModificationTime = DateTime.UtcNow;
        if (message.IsPublished && message.PublishedTime is null)
        {
            message.PublishedTime = DateTime.UtcNow;
        }
        if (!message.IsPublished)
        {
            message.PublishedTime = null;
        }
    }

    private static string? NormalizeCsv(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var items = value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return items.Count == 0 ? null : string.Join(',', items);
    }
}
