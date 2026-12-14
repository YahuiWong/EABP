using System.Collections.Concurrent;
using E.ABP.Modules.NotificationManagement.Domain.Models;
using E.ABP.Modules.NotificationManagement.Domain.Repositories;

namespace E.ABP.Modules.NotificationManagement.Application.Services;

public class InMemoryNotificationStore : INotificationStore
{
    private readonly ConcurrentDictionary<Guid, NotificationMessage> _messages = new();
    private readonly ConcurrentDictionary<string, NotificationUserState> _states = new();

    public Task UpsertAsync(NotificationMessage message)
    {
        _messages[message.Id] = message;
        return Task.CompletedTask;
    }

    public Task<NotificationMessage?> FindAsync(Guid id)
    {
        _messages.TryGetValue(id, out var message);
        return Task.FromResult(message);
    }

    public Task<IReadOnlyList<NotificationMessage>> GetListAsync(string? keyword, bool? isPublished, Guid? tenantId, string? targetScope = null)
    {
        IEnumerable<NotificationMessage> query = _messages.Values;

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x => x.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                                     x.Content.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        if (isPublished.HasValue)
        {
            query = query.Where(x => x.IsPublished == isPublished.Value);
        }

        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId);
        }
        else
        {
            query = query.Where(x => x.TenantId == null);
        }

        if (!string.IsNullOrWhiteSpace(targetScope))
        {
            query = query.Where(x => string.Equals(x.TargetScope, targetScope, StringComparison.OrdinalIgnoreCase));
        }

        var result = query
            .OrderByDescending(x => x.PublishedTime ?? DateTime.MinValue)
            .ThenByDescending(x => x.LastModificationTime)
            .ToList();
        return Task.FromResult((IReadOnlyList<NotificationMessage>)result);
    }

    public Task<IReadOnlyList<NotificationMessage>> GetPublishedListAsync(string? keyword, Guid? tenantId)
    {
        return GetListAsync(keyword, true, tenantId);
    }

    public Task<IDictionary<Guid, NotificationUserState>> GetUserStatesAsync(IReadOnlyCollection<Guid> notificationIds, Guid userId)
    {
        IDictionary<Guid, NotificationUserState> result = _states.Values
            .Where(x => x.UserId == userId && notificationIds.Contains(x.NotificationId))
            .ToDictionary(x => x.NotificationId, x => x);
        return Task.FromResult(result);
    }

    public Task<NotificationUserState?> FindUserStateAsync(Guid notificationId, Guid userId)
    {
        _states.TryGetValue(BuildStateKey(notificationId, userId), out var state);
        return Task.FromResult(state);
    }

    public Task MarkUserStateAsync(Guid notificationId, Guid userId, bool isRead)
    {
        var key = BuildStateKey(notificationId, userId);
        var existing = _states.GetOrAdd(key, _ => new NotificationUserState
        {
            Id = Guid.NewGuid(),
            NotificationId = notificationId,
            UserId = userId,
            CreationTime = DateTime.UtcNow,
            LastModificationTime = DateTime.UtcNow
        });

        existing.IsRead = isRead;
        existing.ReadTime = isRead ? DateTime.UtcNow : null;
        existing.LastModificationTime = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _messages.TryRemove(id, out _);
        foreach (var key in _states.Keys.Where(x => x.StartsWith(id.ToString("N"), StringComparison.OrdinalIgnoreCase)).ToList())
        {
            _states.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }

    private static string BuildStateKey(Guid notificationId, Guid userId) => $"{notificationId:N}:{userId:N}";
}
