namespace E.ABP.Modules.ChatManagement.Application.Services;

public interface IChatPresenceService
{
    Task RegisterAsync(Guid userId, string connectionId);

    Task UnregisterAsync(Guid userId);

    Task<HashSet<Guid>> GetOnlineUserIdsAsync();
}
