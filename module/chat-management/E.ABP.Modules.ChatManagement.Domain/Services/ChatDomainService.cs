using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Entities;

namespace E.ABP.Modules.ChatManagement.Domain.Services;

public class ChatDomainService : IChatDomainService, ITransientDependency
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ChatManagementOptions _options;

    public ChatDomainService(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        ICurrentTenant currentTenant,
        IOptions<ChatManagementOptions> options)
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _currentTenant = currentTenant;
        _options = options.Value;
    }

    [UnitOfWork]
    public virtual async Task<bool> CanUserAccessConversationAsync(Guid userId, Guid conversationId)
    {
        var conversation = await _conversationRepository.GetAsync(conversationId);
        return await IsMemberOfConversationAsync(userId, conversation);
    }

    [UnitOfWork]
    public virtual async Task<bool> CanSendMessageToConversationAsync(Guid userId, Guid conversationId)
    {
        if (!await CanUserAccessConversationAsync(userId, conversationId))
        {
            return false;
        }

        var conversation = await _conversationRepository.GetAsync(conversationId);
        return conversation.Type == "Group" || !IsSystemUser(userId);
    }

    public virtual async Task<int> GetUnreadMessageCountAsync(Guid userId, Guid? conversationId = null)
    {
        return await _messageRepository.GetUnreadCountAsync(userId, conversationId);
    }

    protected virtual async Task<bool> IsMemberOfConversationAsync(Guid userId, Conversation conversation)
    {
        if (conversation == null)
        {
            return false;
        }

        var memberIds = ParseMemberIds(conversation.Members);
        return memberIds.Contains(userId);
    }

    protected virtual List<Guid> ParseMemberIds(string membersJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(membersJson))
            {
                return new List<Guid>();
            }

            // 尝试解析为 JSON 数组格式 ["id1","id2"]
            if (membersJson.Trim().StartsWith("["))
            {
                var memberIds = System.Text.Json.JsonSerializer.Deserialize<List<string>>(membersJson) ?? new List<string>();
                return memberIds.Select(id => Guid.Parse(id)).ToList();
            }

            // 处理逗号分隔的字符串格式 "id1,id2" 或纯 GUID 字符串
            var ids = membersJson.Split(',')
                .Select(s => s.Trim().Trim('"'))
                .Where(s => !string.IsNullOrWhiteSpace(s) && Guid.TryParse(s, out _))
                .Select(s => Guid.Parse(s))
                .ToList();
            return ids;
        }
        catch
        {
            return new List<Guid>();
        }
    }

    protected virtual bool IsSystemUser(Guid userId)
    {
        return userId == _options.SystemUserId;
    }
}
