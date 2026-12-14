using E.ABP.Modules.NotificationManagement.Domain.Models;

namespace E.ABP.Modules.NotificationManagement.Domain.Repositories;

public interface INotificationStore
{
    Task UpsertAsync(NotificationMessage message);

    Task<NotificationMessage?> FindAsync(Guid id);

    Task<IReadOnlyList<NotificationMessage>> GetListAsync(string? keyword, bool? isPublished, Guid? tenantId, string? targetScope = null);

    Task<IReadOnlyList<NotificationMessage>> GetPublishedListAsync(string? keyword, Guid? tenantId);

    Task<IDictionary<Guid, NotificationUserState>> GetUserStatesAsync(IReadOnlyCollection<Guid> notificationIds, Guid userId);

    Task<NotificationUserState?> FindUserStateAsync(Guid notificationId, Guid userId);

    Task MarkUserStateAsync(Guid notificationId, Guid userId, bool isRead);

    Task DeleteAsync(Guid id);
}
