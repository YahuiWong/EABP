using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.Domain.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Entities;

namespace E.ABP.Modules.ChatManagement.Domain.Repositories;

public interface IMessageRepository : ISqlSugarRepository<Message, Guid>
{
    Task<List<Message>> GetListAsync(
        Guid conversationId,
        int skipCount = 0,
        int maxResult = 20,
        string? minCreationTime = null);

    Task<int> GetUnreadCountAsync(Guid userId, Guid? conversationId = null);

    Task MarkMessagesAsReadAsync(Guid userId, Guid conversationId);

    Task<List<Message>> GetRecentMessagesAsync(Guid userId, int count = 10);

    Task<int> GetTotalCountAsync(Guid conversationId, DateTime? startTime = null, DateTime? endTime = null);
}
