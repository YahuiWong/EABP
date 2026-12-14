using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.ChatManagement.Domain.Services;

public interface IChatDomainService : ITransientDependency
{
    Task<bool> CanUserAccessConversationAsync(Guid userId, Guid conversationId);

    Task<bool> CanSendMessageToConversationAsync(Guid userId, Guid conversationId);

    Task<int> GetUnreadMessageCountAsync(Guid userId, Guid? conversationId = null);
}
