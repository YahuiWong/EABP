using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;

public interface INotificationManagementService : IApplicationService, IRemoteService
{
    Task<NotificationDto> UpsertAsync(UpsertNotificationInput input);

    Task<NotificationDto?> GetAsync(Guid id);

    Task<IReadOnlyList<NotificationDto>> GetListAsync(NotificationGetListInput input);

    Task<NotificationDto> PublishAsync(Guid id, bool isPublished = true);

    Task<IReadOnlyList<NotificationDto>> BatchPublishAsync(NotificationBatchPublishInput input);

    Task<IReadOnlyList<UserNotificationDto>> GetMyListAsync(UserNotificationGetListInput input);

    Task<UserNotificationDto?> GetMyAsync(Guid id);

    Task<UserNotificationDto> MarkAsReadAsync(Guid id);

    Task<UserNotificationDto> MarkAsUnreadAsync(Guid id);

    Task DeleteAsync(Guid id);
}
