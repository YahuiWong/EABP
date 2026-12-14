using System.ComponentModel.DataAnnotations;
using System.Linq;
using E.ABP.Framework.EventBus;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Domain.Dtos;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.Domain.Services;
using E.ABP.Modules.ChatManagement.Domain.Shared.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;

namespace E.ABP.Modules.ChatManagement.Application;

using Services;

[Authorize]
public class ChatService : ApplicationService, IChatService
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IWebSocketConnectionService _webSocketConnectionService;
    private readonly ChatDomainService _chatDomainService;
    private readonly IEabpEventPublisher _eventPublisher;
    private readonly IChatPresenceService _presence;

    public ChatService(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        IWebSocketConnectionService webSocketConnectionService,
        ChatDomainService chatDomainService,
        IEabpEventPublisher eventPublisher,
        IChatPresenceService presence)
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _webSocketConnectionService = webSocketConnectionService;
        _chatDomainService = chatDomainService;
        _eventPublisher = eventPublisher;
        _presence = presence;
    }

    [HttpPost]
    [Route("chat-management/send-message")]
    public async Task<MessageDto> SendMessageAsync(SendMessageInput input)
    {
        // 验证输入
        ValidateModel(input);

        // 验证会话访问权限
        if (!await _chatDomainService.CanUserAccessConversationAsync(CurrentUser.Id!.Value, input.ConversationId))
        {
            throw new UserFriendlyException("无法访问该会话");
        }

        // 验证发送权限
        if (!await _chatDomainService.CanSendMessageToConversationAsync(CurrentUser.Id!.Value, input.ConversationId))
        {
            throw new UserFriendlyException("无权向该会话发送消息");
        }

        // 当多租户启用时使用当前租户ID，否则使用 Guid.Empty（单租户模式）
        var tenantId = CurrentTenant.Id ?? Guid.Empty;

        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            input.ConversationId,
            CurrentUser.Id!.Value,
            input.Content);

        await _messageRepository.InsertAsync(message);

        // 更新会话的最后消息时间
        var conversation = await _conversationRepository.GetAsync(input.ConversationId);
        if (conversation != null)
        {
            conversation.LastMessageTime = message.CreationTime;
            conversation.LastMessageContent = input.Content;
            await _conversationRepository.UpdateAsync(conversation);
        }

        // 推送消息给接收者（本地实例）
        var receiverIds = ParseMemberIds(conversation.Members).Where(id => id != message.SenderId).ToList();

        await PushMessageToConversationAsync(conversation, message);

        // 发布分布式事件，跨实例投递
        await _eventPublisher.PublishAsync(new ChatMessageSentEto
        {
            MessageId = message.Id,
            ConversationId = conversation.Id,
            SenderId = message.SenderId,
            Content = input.Content,
            ReceiverIds = receiverIds,
            CreationTime = message.CreationTime
        }, onUnitOfWorkComplete: true);

        return ObjectMapper.Map<Message, MessageDto>(message);
    }

    [HttpPost]
    [Route("chat-management/conversation")]
    public async Task<ConversationDto> CreateConversationAsync(CreateConversationInput input)
    {
        var currentUserId = CurrentUser.Id!.Value;

        // 构建成员列表（包含当前用户）
        var memberIds = new List<Guid>(input.Members ?? new List<Guid>());
        if (!memberIds.Contains(currentUserId))
        {
            memberIds.Add(currentUserId);
        }

        var membersJson = string.Join(",", memberIds.Select(m => m.ToString()));

        // 根据类型创建会话
        // 当多租户启用时使用当前租户ID，否则使用 Guid.Empty（单租户模式）
        var tenantId = CurrentTenant.Id ?? Guid.Empty;

        Conversation conversation;
        if (input.Type == "Group")
        {
            conversation = Conversation.CreateGroupConversation(
                Guid.NewGuid(),
                tenantId,
                input.Name,
                input.Description ?? "",
                membersJson);
        }
        else
        {
            conversation = Conversation.CreatePrivateConversation(
                Guid.NewGuid(),
                tenantId,
                input.Name,
                membersJson);
        }

        // 设置额外属性
        conversation.CreatorId = currentUserId;

        await _conversationRepository.InsertAsync(conversation);

        return ObjectMapper.Map<Conversation, ConversationDto>(conversation);
    }

    [HttpGet]
    [Route("chat-management/conversations")]
    public async Task<PagedResultDto<ConversationDto>> GetConversationsAsync(GetConversationsInput input)
    {
        var currentUserId = CurrentUser.Id!.Value;

        // 获取用户参与的会话列表
        var conversations = await _conversationRepository.GetListByUserIdAsync(
            currentUserId,
            input.SkipCount,
            input.MaxResultCount);

        var total = await _conversationRepository.GetCountAsync(currentUserId);

        // 计算未读消息数
        var conversationIds = conversations.Select(c => c.Id).ToList();
        var unreadCounts = await GetUnreadCountsByConversations(conversationIds, currentUserId);

        return new PagedResultDto<ConversationDto>(
            total,
            conversations.Select(c =>
            {
                var dto = ObjectMapper.Map<Conversation, ConversationDto>(c);
                dto.UnreadCount = unreadCounts.TryGetValue(c.Id, out var count) ? count : 0;
                return dto;
            }).ToList()
        );
    }

    [HttpGet]
    [Route("chat-management/message-history")]
    public async Task<PagedResultDto<MessageDto>> GetMessageHistoryAsync(GetMessageHistoryInput input)
    {
        var currentUserId = CurrentUser.Id!.Value;

        // 验证会话访问权限
        if (!await _chatDomainService.CanUserAccessConversationAsync(currentUserId, input.ConversationId))
        {
            throw new UserFriendlyException("无法访问该会话的消息历史");
        }

        var minCreationTime = input.StartTime?.ToString("o");

        var messages = await _messageRepository.GetListAsync(
            input.ConversationId,
            input.SkipCount,
            input.MaxResultCount,
            minCreationTime);

        var total = await _messageRepository.GetTotalCountAsync(input.ConversationId, input.StartTime, input.EndTime);

        // 标记已读
        await MarkMessagesAsReadInternal(input.ConversationId, currentUserId);

        return new PagedResultDto<MessageDto>(
            total,
            messages.Select(m => ObjectMapper.Map<Message, MessageDto>(m)).ToList()
        );
    }

    [HttpPost]
    [Route("chat-management/mark-read")]
    public async Task MarkMessagesAsReadAsync(MarkMessagesAsReadInput input)
    {
        var currentUserId = CurrentUser.Id!.Value;

        // 验证会话访问权限
        if (!await _chatDomainService.CanUserAccessConversationAsync(currentUserId, input.ConversationId))
        {
            throw new UserFriendlyException("无法访问该会话");
        }

        await MarkMessagesAsReadInternal(input.ConversationId, currentUserId, input.MessageIds);
    }

    [HttpGet]
    [Route("chat-management/unread-count")]
    public async Task<int> GetUnreadMessageCountAsync(GetUnreadMessageCountInput input)
    {
        var currentUserId = CurrentUser.Id!.Value;

        if (input.ConversationId.HasValue)
        {
            // 验证会话访问权限
            if (!await _chatDomainService.CanUserAccessConversationAsync(currentUserId, input.ConversationId.Value))
            {
                return 0;
            }

            return await _conversationRepository.GetUnreadMessageCountAsync(currentUserId, input.ConversationId.Value);
        }

        // 获取所有未读消息数
        return await _conversationRepository.GetUnreadMessageCountAsync(currentUserId, null);
    }

    [HttpGet]
    [Route("chat-management/online-users")]
    public async Task<List<OnlineUserDto>> GetOnlineUsersAsync()
    {
        var localUsers = await _webSocketConnectionService.GetOnlineUsersAsync();
        var localUserIds = localUsers.Where(u => u.UserId.HasValue).Select(u => u.UserId.Value).ToHashSet();

        var remoteUserIds = await _presence.GetOnlineUserIdsAsync();
        var remoteOnlyIds = remoteUserIds.Except(localUserIds).ToList();

        var result = localUsers.Select(u => new OnlineUserDto
        {
            ConnectionId = u.ConnnectionId,
            UserId = u.UserId,
            Username = u.Username,
            TenantId = u.TenantId,
            Roles = u.Roles,
            LastActivityTime = u.LoginTime
        }).ToList();

        // 补充远程实例上的在线用户（仅 userId）
        foreach (var remoteUserId in remoteOnlyIds)
        {
            result.Add(new OnlineUserDto
            {
                UserId = remoteUserId,
                Username = null,
                TenantId = null,
                Roles = new List<string>(),
                LastActivityTime = default
            });
        }

        return result;
    }

    private async Task MarkMessagesAsReadInternal(Guid conversationId, Guid userId, List<Guid>? messageIds = null)
    {
        if (messageIds == null || messageIds.Count == 0)
        {
            // 标记会话所有消息为已读
            await _messageRepository.MarkMessagesAsReadAsync(userId, conversationId);
        }
        else
        {
            // 标记指定消息为已读
            var messages = await _messageRepository.GetListAsync(conversationId);
            var messagesToMark = messages.Where(m => messageIds.Contains(m.Id)).ToList();
            foreach (var message in messagesToMark)
            {
                message.Status = "Read";
                await _messageRepository.UpdateAsync(message);
            }
        }
    }

    private async Task<Dictionary<Guid, int>> GetUnreadCountsByConversations(List<Guid> conversationIds, Guid userId)
    {
        var counts = new Dictionary<Guid, int>();

        foreach (var conversationId in conversationIds)
        {
            var count = await _conversationRepository.GetUnreadMessageCountAsync(userId, conversationId);
            counts[conversationId] = count;
        }

        return counts;
    }

    private async Task PushMessageToConversationAsync(Conversation conversation, Message message)
    {
        var receiverIds = ParseMemberIds(conversation.Members).Where(id => id != message.SenderId).ToList();

        if (receiverIds.Count > 0)
        {
            await _webSocketConnectionService.SendNoticeToUsersAsync(
                receiverIds,
                "ChatMessage",
                $"来自 {message.SenderId} 的消息",
                message.Content);
        }
    }

    private List<Guid> ParseMemberIds(string membersJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(membersJson))
            {
                return new List<Guid>();
            }

            var ids = membersJson.Trim('[').Trim(']').Split(',')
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

    private void ValidateModel(SendMessageInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("消息内容不能为空");
        }

        if (input.ConversationId == Guid.Empty)
        {
            throw new UserFriendlyException("会话ID无效");
        }

        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new UserFriendlyException("消息内容不能为空");
        }

        if (input.Content.Length > 10000)
        {
            throw new UserFriendlyException("消息内容过长");
        }
    }
}
