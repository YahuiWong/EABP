using System.Linq.Expressions;
using Volo.Abp.Domain.Repositories;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.ChatManagement.Domain.Entities;

namespace E.ABP.Modules.ChatManagement.Domain.Repositories;

public interface IConversationRepository : ISqlSugarRepository<Conversation, Guid>
{
    Task<List<Conversation>> GetListByUserIdAsync(
        Guid userId,
        int skipCount = 0,
        int maxResult = 10,
        string? searchString = null);

    Task<int> GetUnreadMessageCountAsync(Guid userId, Guid? conversationId = null);

    Task<List<Conversation>> GetPrivateConversationsAsync(Guid userId);

    Task<int> GetCountAsync(Guid userId);
}
