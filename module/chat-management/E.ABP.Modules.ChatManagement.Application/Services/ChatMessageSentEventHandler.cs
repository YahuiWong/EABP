using System.Collections.Concurrent;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Domain.Shared.Events;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace E.ABP.Modules.ChatManagement.Application.Services;

public class ChatMessageSentEventHandler :
    ILocalEventHandler<ChatMessageSentEto>,
    IDistributedEventHandler<ChatMessageSentEto>,
    ITransientDependency
{
    private readonly IWebSocketConnectionService _webSocketConnectionService;
    private readonly ConcurrentDictionary<Guid, DateTime> _processedMessages = new();
    private const int DedupTtlSeconds = 10;

    public ChatMessageSentEventHandler(IWebSocketConnectionService webSocketConnectionService)
    {
        _webSocketConnectionService = webSocketConnectionService;
    }

    public async Task HandleEventAsync(ChatMessageSentEto eventData)
    {
        // 去重：同一消息在同一实例只推送一次
        if (!_processedMessages.TryAdd(eventData.MessageId, DateTime.UtcNow))
        {
            return;
        }

        // 清理过期记录
        var now = DateTime.UtcNow;
        foreach (var kvp in _processedMessages)
        {
            if (now - kvp.Value > TimeSpan.FromSeconds(DedupTtlSeconds))
            {
                _processedMessages.TryRemove(kvp.Key, out _);
            }
        }

        // 仅推送到本实例上在线的接收者
        var onlineUsers = await _webSocketConnectionService.GetOnlineUsersAsync();
        var onlineReceiverIds = eventData.ReceiverIds
            .Where(id => onlineUsers.Any(u => u.UserId == id))
            .ToList();

        if (onlineReceiverIds.Count > 0)
        {
            await _webSocketConnectionService.SendNoticeToUsersAsync(
                onlineReceiverIds,
                "ChatMessage",
                $"来自 {eventData.SenderId} 的消息",
                eventData.Content);
        }
    }
}
