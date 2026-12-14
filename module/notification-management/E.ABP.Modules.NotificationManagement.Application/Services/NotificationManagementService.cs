using E.ABP.Framework.WebSocket;
using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;
using E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;
using E.ABP.Modules.NotificationManagement.Domain.Models;
using E.ABP.Modules.NotificationManagement.Domain.Repositories;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.NotificationManagement.Application.Services;

public class NotificationManagementService : ApplicationService, INotificationManagementService
{
    private readonly INotificationStore _notificationStore;
    private readonly IWebSocketConnectionService _webSocketConnectionService;

    public NotificationManagementService(
        INotificationStore notificationStore,
        IWebSocketConnectionService webSocketConnectionService)
    {
        _notificationStore = notificationStore;
        _webSocketConnectionService = webSocketConnectionService;
    }

    [HttpPost]
    [Route("notification-management/upsert")]
    public async Task<NotificationDto> UpsertAsync(UpsertNotificationInput input)
    {
        ValidateInput(input);

        var existing = input.Id.HasValue ? await _notificationStore.FindAsync(input.Id.Value) : null;
        var entity = existing ?? CreateDefault(input.Id ?? Guid.NewGuid());
        var wasPublished = entity.IsPublished;

        entity.Title = input.Title.Trim();
        entity.Content = input.Content.Trim();
        entity.Type = string.IsNullOrWhiteSpace(input.Type) ? "System" : input.Type.Trim();
        entity.IsPublished = input.IsPublished;
        entity.TargetScope = NormalizeTargetScope(input.TargetScope);
        entity.TargetUserIds = JoinDistinct(input.TargetUserIds);
        entity.TargetRoleNames = JoinDistinct(input.TargetRoleNames);
        entity.TenantId = input.TenantId ?? GetCurrentTenantId();
        entity.LastModificationTime = DateTime.UtcNow;
        entity.PublishedTime = entity.IsPublished ? entity.PublishedTime ?? DateTime.UtcNow : null;

        await _notificationStore.UpsertAsync(entity);

        if (entity.IsPublished && !wasPublished)
        {
            await PushPublishedNotificationAsync(entity);
        }

        return MapToDto(entity);
    }

    [HttpGet]
    [Route("notification-management/{id}")]
    public async Task<NotificationDto?> GetAsync(Guid id)
    {
        var entity = await _notificationStore.FindAsync(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpGet]
    [Route("notification-management")]
    public async Task<IReadOnlyList<NotificationDto>> GetListAsync(NotificationGetListInput input)
    {
        var entities = await _notificationStore.GetListAsync(
            input.Keyword,
            input.IsPublished,
            input.TenantId ?? GetCurrentTenantId(),
            input.TargetScope);
        return entities.Select(MapToDto).ToList();
    }

    [HttpPost]
    [Route("notification-management/{id}/publish")]
    public async Task<NotificationDto> PublishAsync(Guid id, bool isPublished = true)
    {
        var entity = await _notificationStore.FindAsync(id);
        if (entity is null)
        {
            throw new UserFriendlyException("Notification not found.");
        }

        var shouldPush = !entity.IsPublished && isPublished;
        entity.IsPublished = isPublished;
        entity.LastModificationTime = DateTime.UtcNow;
        entity.PublishedTime = isPublished ? entity.PublishedTime ?? DateTime.UtcNow : null;
        await _notificationStore.UpsertAsync(entity);

        if (shouldPush)
        {
            await PushPublishedNotificationAsync(entity);
        }

        return MapToDto(entity);
    }

    [HttpPost]
    [Route("notification-management/batch-publish")]
    public async Task<IReadOnlyList<NotificationDto>> BatchPublishAsync(NotificationBatchPublishInput input)
    {
        if (input.Ids.Count == 0)
        {
            return [];
        }

        var results = new List<NotificationDto>(input.Ids.Count);
        foreach (var id in input.Ids.Distinct())
        {
            results.Add(await PublishAsync(id, input.IsPublished));
        }

        return results;
    }

    [Authorize]
    [HttpGet]
    [Route("notification-management/my-list")]
    public async Task<IReadOnlyList<UserNotificationDto>> GetMyListAsync(UserNotificationGetListInput input)
    {
        var currentUserId = GetCurrentUserId() ?? throw new UserFriendlyException("当前用户未登录");
        var currentRoles = GetCurrentRoles();
        var currentTenantId = GetCurrentTenantId();
        var entities = await _notificationStore.GetPublishedListAsync(input.Keyword, currentTenantId);
        var visible = entities
            .Where(x => IsVisibleToUser(x, currentUserId, currentRoles, currentTenantId))
            .ToList();

        var states = await _notificationStore.GetUserStatesAsync(visible.Select(x => x.Id).ToList(), currentUserId);

        var result = visible
            .Select(x => MapToUserDto(x, states.TryGetValue(x.Id, out var state) ? state : null))
            .Where(x => !input.IsRead.HasValue || x.IsRead == input.IsRead.Value)
            .ToList();
        return result;
    }

    [Authorize]
    [HttpGet]
    [Route("notification-management/{id}/my")]
    public async Task<UserNotificationDto?> GetMyAsync(Guid id)
    {
        var currentUserId = GetCurrentUserId() ?? throw new UserFriendlyException("当前用户未登录");
        var entity = await _notificationStore.FindAsync(id);
        if (entity is null || !entity.IsPublished)
        {
            return null;
        }

        var currentRoles = GetCurrentRoles();
        if (!IsVisibleToUser(entity, currentUserId, currentRoles, GetCurrentTenantId()))
        {
            return null;
        }

        var state = await _notificationStore.FindUserStateAsync(id, currentUserId);
        return MapToUserDto(entity, state);
    }

    [Authorize]
    [HttpPost]
    [Route("notification-management/{id}/read")]
    public async Task<UserNotificationDto> MarkAsReadAsync(Guid id)
    {
        return await ChangeReadStateAsync(id, true);
    }

    [Authorize]
    [HttpPost]
    [Route("notification-management/{id}/unread")]
    public async Task<UserNotificationDto> MarkAsUnreadAsync(Guid id)
    {
        return await ChangeReadStateAsync(id, false);
    }

    [HttpDelete]
    [Route("notification-management/{id}")]
    public Task DeleteAsync(Guid id)
    {
        return _notificationStore.DeleteAsync(id);
    }

    private async Task<UserNotificationDto> ChangeReadStateAsync(Guid id, bool isRead)
    {
        var currentUserId = GetCurrentUserId() ?? throw new UserFriendlyException("当前用户未登录");
        var entity = await _notificationStore.FindAsync(id);
        if (entity is null || !entity.IsPublished)
        {
            throw new UserFriendlyException("Notification not found.");
        }

        var currentRoles = GetCurrentRoles();
        if (!IsVisibleToUser(entity, currentUserId, currentRoles, GetCurrentTenantId()))
        {
            throw new UserFriendlyException("Notification not found.");
        }

        await _notificationStore.MarkUserStateAsync(id, currentUserId, isRead);
        var state = await _notificationStore.FindUserStateAsync(id, currentUserId);
        return MapToUserDto(entity, state);
    }

    private async Task PushPublishedNotificationAsync(NotificationMessage entity)
    {
        if (!entity.IsPublished)
        {
            return;
        }

        switch (entity.TargetScope)
        {
            case NotificationTargetScope.Users:
            {
                var userIds = ParseGuidTargets(entity.TargetUserIds);
                if (userIds.Count > 0)
                {
                    await _webSocketConnectionService.SendNoticeToUsersAsync(userIds, entity.Type, entity.Title, entity.Content);
                }
                break;
            }
            case NotificationTargetScope.Tenant when entity.TenantId.HasValue:
                await _webSocketConnectionService.BroadcastNoticeToTenantAsync(entity.TenantId.Value, entity.Type, entity.Title, entity.Content);
                break;
            case NotificationTargetScope.Roles:
            {
                var roles = ParseTargets(entity.TargetRoleNames);
                if (roles.Count > 0)
                {
                    await _webSocketConnectionService.SendNoticeToRolesAsync(roles, entity.Type, entity.Title, entity.Content);
                }
                break;
            }
            default:
                await _webSocketConnectionService.BroadcastNoticeAsync(entity.Type, entity.Title, entity.Content);
                break;
        }
    }

    private static NotificationMessage CreateDefault(Guid id)
    {
        return new NotificationMessage
        {
            Id = id
        };
    }

    private static void ValidateInput(UpsertNotificationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
        {
            throw new UserFriendlyException("Notification title cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new UserFriendlyException("Notification content cannot be empty.");
        }

        var targetScope = NormalizeTargetScope(input.TargetScope);
        if (targetScope == NotificationTargetScope.Users && input.TargetUserIds.Count == 0)
        {
            throw new UserFriendlyException("请至少指定一个目标用户。");
        }

        if (targetScope == NotificationTargetScope.Roles && input.TargetRoleNames.Count == 0)
        {
            throw new UserFriendlyException("请至少指定一个目标角色。");
        }
    }

    private static string NormalizeTargetScope(string? targetScope)
    {
        var normalized = string.IsNullOrWhiteSpace(targetScope) ? NotificationTargetScope.All : targetScope.Trim();
        if (!NotificationTargetScope.AllValues.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException($"Unsupported target scope: {targetScope}");
        }

        return NotificationTargetScope.AllValues.First(x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsVisibleToUser(NotificationMessage entity, Guid currentUserId, IReadOnlyCollection<string> currentRoles, Guid? currentTenantId)
    {
        if (entity.TenantId != currentTenantId)
        {
            return false;
        }

        return entity.TargetScope switch
        {
            NotificationTargetScope.All => true,
            NotificationTargetScope.Tenant => entity.TenantId == currentTenantId,
            NotificationTargetScope.Users => ParseGuidTargets(entity.TargetUserIds).Contains(currentUserId),
            NotificationTargetScope.Roles => ParseTargets(entity.TargetRoleNames)
                .Any(targetRole => currentRoles.Any(currentRole => string.Equals(currentRole, targetRole, StringComparison.OrdinalIgnoreCase))),
            _ => true
        };
    }

    private static NotificationDto MapToDto(NotificationMessage entity)
    {
        return new NotificationDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Content = entity.Content,
            Type = entity.Type,
            IsPublished = entity.IsPublished,
            TargetScope = entity.TargetScope,
            TargetUserIds = ParseTargets(entity.TargetUserIds),
            TargetRoleNames = ParseTargets(entity.TargetRoleNames),
            TenantId = entity.TenantId,
            PublishedTime = entity.PublishedTime,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static UserNotificationDto MapToUserDto(NotificationMessage entity, NotificationUserState? state)
    {
        return new UserNotificationDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Content = entity.Content,
            Type = entity.Type,
            IsPublished = entity.IsPublished,
            TargetScope = entity.TargetScope,
            TargetUserIds = ParseTargets(entity.TargetUserIds),
            TargetRoleNames = ParseTargets(entity.TargetRoleNames),
            TenantId = entity.TenantId,
            PublishedTime = entity.PublishedTime,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime,
            IsRead = state?.IsRead ?? false,
            ReadTime = state?.ReadTime
        };
    }

    private static string? JoinDistinct(IEnumerable<string> values)
    {
        var items = values
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return items.Count == 0 ? null : string.Join(',', items);
    }

    private static List<string> ParseTargets(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<Guid> ParseGuidTargets(string? value)
    {
        return ParseTargets(value)
            .Select(item => Guid.TryParse(item, out var parsed) ? parsed : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();
    }

    private Guid? GetCurrentTenantId()
    {
        try
        {
            return CurrentTenant?.Id;
        }
        catch
        {
            return null;
        }
    }

    private Guid? GetCurrentUserId()
    {
        try
        {
            return CurrentUser?.Id;
        }
        catch
        {
            return null;
        }
    }

    private List<string> GetCurrentRoles()
    {
        try
        {
            return CurrentUser?.Roles?.ToList() ?? [];
        }
        catch
        {
            return [];
        }
    }
}
