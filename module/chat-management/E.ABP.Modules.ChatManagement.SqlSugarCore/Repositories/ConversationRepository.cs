using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using E.ABP.Modules.ChatManagement.Domain.Repositories;

namespace E.ABP.Modules.ChatManagement.SqlSugarCore.Repositories;

public class ConversationRepository : SqlSugarRepository<Conversation, Guid>, IConversationRepository, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;

    public ConversationRepository(
        ISugarDbContextProvider<ISqlSugarDbContext> dbContextProvider,
        IOptions<DbConnOptions>? dbConnOptions = null,
        ICurrentTenant? currentTenant = null)
        : base(dbContextProvider, dbConnOptions)
    {
        _currentTenant = currentTenant ?? throw new ArgumentNullException(nameof(currentTenant));
    }

    public async Task<List<Conversation>> GetListByUserIdAsync(
        Guid userId,
        int skipCount = 0,
        int maxResult = 10,
        string? searchString = null)
    {
        var client = await GetDbContextAsync();

        // 多租户过滤（当多租户启用时使用当前租户ID，否则使用 Guid.Empty）
        var tenantId = _currentTenant.Id ?? Guid.Empty;

        // 用户参与的会话
        // Members 字段存储的是 JSON 数组格式的会话成员ID列表
        var userIdStr = userId.ToString();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var list = await client.Queryable<Conversation>()
                .Where(c => c.TenantId == tenantId &&
                           (c.CreatorId == userId || c.Members.Contains(userIdStr)) &&
                           c.Name.Contains(searchString))
                .OrderBy("LastMessageTime DESC")
                .Skip(skipCount * maxResult)
                .Take(maxResult)
                .ToListAsync();

            return list;
        }
        else
        {
            var list = await client.Queryable<Conversation>()
                .Where(c => c.TenantId == tenantId &&
                           (c.CreatorId == userId || c.Members.Contains(userIdStr)))
                .OrderBy("LastMessageTime DESC")
                .Skip(skipCount * maxResult)
                .Take(maxResult)
                .ToListAsync();

            return list;
        }
    }

    public async Task<List<Conversation>> GetPrivateConversationsAsync(Guid userId)
    {
        var client = await GetDbContextAsync();

        var conversations = await client.Queryable<Conversation>()
            .Where(c => c.Type == "Private" && c.Members.Contains(userId.ToString()))
            .OrderBy("LastMessageTime DESC")
            .ToListAsync();

        return conversations;
    }

    public async Task<int> GetUnreadMessageCountAsync(Guid userId, Guid? conversationId = null)
    {
        var client = await GetDbContextAsync();

        // 多租户过滤（当多租户启用时使用当前租户ID，否则使用 Guid.Empty）
        var tenantId = _currentTenant.Id ?? Guid.Empty;

        var userIdStr = userId.ToString();
        var conversationIds = await client.Queryable<Conversation>()
            .Where(c => c.TenantId == tenantId && (c.CreatorId == userId || c.Members.Contains(userIdStr)))
            .Select(c => c.Id)
            .ToListAsync();

        if (conversationIds.Count == 0)
        {
            return 0;
        }

        var query = client.Queryable<Message>()
            .Where(m =>
                m.Status == "Sent"
                && m.SenderId != userId
                && m.TenantId == tenantId
                && conversationIds.Contains(m.ConversationId));

        if (conversationId.HasValue)
        {
            query = query.Where(m => m.ConversationId == conversationId.Value);
        }

        return await query.CountAsync();
    }

    public async Task<int> GetCountAsync(Guid userId)
    {
        var client = await GetDbContextAsync();

        // 多租户过滤（当多租户启用时使用当前租户ID，否则使用 Guid.Empty）
        var tenantId = _currentTenant.Id ?? Guid.Empty;

        // 用户参与的会话数量
        var userIdStr = userId.ToString();

        return await client.Queryable<Conversation>()
            .Where(c => c.TenantId == tenantId &&
                       (c.CreatorId == userId || c.Members.Contains(userIdStr)))
            .CountAsync();
    }
}
