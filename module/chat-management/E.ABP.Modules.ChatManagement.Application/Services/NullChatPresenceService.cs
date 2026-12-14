using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.ChatManagement.Application.Services;

public class NullChatPresenceService : IChatPresenceService, ITransientDependency
{
    public Task RegisterAsync(Guid userId, string connectionId) => Task.CompletedTask;

    public Task UnregisterAsync(Guid userId) => Task.CompletedTask;

    public Task<HashSet<Guid>> GetOnlineUserIdsAsync() => Task.FromResult(new HashSet<Guid>());
}
