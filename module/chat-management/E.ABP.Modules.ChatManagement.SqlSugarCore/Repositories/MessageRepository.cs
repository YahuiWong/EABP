using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using E.ABP.Modules.ChatManagement.Domain.Repositories;

namespace E.ABP.Modules.ChatManagement.SqlSugarCore.Repositories;

#nullable enable

public class MessageRepository : SqlSugarRepository<Message, Guid>, IMessageRepository, ITransientDependency
{
    public MessageRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> dbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null)
        : base(dbContextProvider, dbConnOptions)
    {
    }

    public async Task<List<Message>> GetListAsync(
        Guid conversationId,
        int skipCount = 0,
        int maxResult = 20,
        string? minCreationTime = null)
    {
        var client = await GetDbContextAsync();

        var query = client.Queryable<Message>()
            .Where(m => m.ConversationId == conversationId);

        if (!string.IsNullOrWhiteSpace(minCreationTime) && DateTime.TryParse(minCreationTime, out var minTime))
        {
            query = query.Where(m => m.CreationTime > minTime);
        }

        return await query
            .OrderBy(m => m.CreationTime, OrderByType.Asc)
            .Skip(skipCount * maxResult)
            .Take(maxResult)
            .ToListAsync();
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, Guid? conversationId = null)
    {
        var client = await GetDbContextAsync();

        var query = client.Queryable<Message>()
            .Where(m => m.Status == "Sent" && !m.SenderId.Equals(userId));

        if (conversationId.HasValue)
        {
            query = query.Where(m => m.ConversationId == conversationId.Value);
        }

        return await query.CountAsync();
    }

    public async Task MarkMessagesAsReadAsync(Guid userId, Guid conversationId)
    {
        var client = await GetDbContextAsync();

        var messages = await client.Queryable<Message>()
            .Where(m => m.ConversationId == conversationId
                && !m.SenderId.Equals(userId)
                && (m.Status == "Sent" || m.Status == "Delivered"))
            .ToListAsync();

        foreach (var message in messages)
        {
            message.Status = "Read";
            await UpdateAsync(message);
        }
    }

    public async Task<List<Message>> GetRecentMessagesAsync(Guid userId, int count = 10)
    {
        var client = await GetDbContextAsync();

        // 获取用户发送或接收的最新消息
        // 方案1: 简单实现 - 只查询用户发送的消息
        // 方案2: 完整实现 - 需要查询用户参与的所有会话，然后获取这些会话的最新消息
        // 这里采用方案1作为初步实现，完整实现需要联合查询 Conversation 和 Message

        var messages = await client.Queryable<Message>()
            .Where(m => m.SenderId == userId)
            .OrderBy(m => m.CreationTime, OrderByType.Desc)
            .Take(count)
            .ToListAsync();

        return messages;
    }

    public async Task<int> GetTotalCountAsync(Guid conversationId, DateTime? startTime = null, DateTime? endTime = null)
    {
        var client = await GetDbContextAsync();

        var query = client.Queryable<Message>()
            .Where(m => m.ConversationId == conversationId);

        if (startTime.HasValue)
        {
            query = query.Where(m => m.CreationTime >= startTime.Value);
        }

        if (endTime.HasValue)
        {
            query = query.Where(m => m.CreationTime <= endTime.Value);
        }

        return await query.CountAsync();
    }
}
