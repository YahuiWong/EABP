using System.Collections.Concurrent;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Domain.Shared.Events;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace E.ABP.Modules.Admin.Web.Services;

public class ChatMessageRealtimeForwarder :
    ILocalEventHandler<ChatMessageSentEto>,
    IDistributedEventHandler<ChatMessageSentEto>,
    ITransientDependency
{
    private readonly IWebSocketConnectionService _webSocketConnectionService;
    private readonly ILogger<ChatMessageRealtimeForwarder> _logger;
    private readonly ConcurrentDictionary<Guid, DateTime> _processedMessages = new();
    private const int DedupTtlSeconds = 10;

    public ChatMessageRealtimeForwarder(
        IWebSocketConnectionService webSocketConnectionService,
        ILogger<ChatMessageRealtimeForwarder> logger)
    {
        _webSocketConnectionService = webSocketConnectionService;
        _logger = logger;
    }

    public async Task HandleEventAsync(ChatMessageSentEto eventData)
    {
        if (!_processedMessages.TryAdd(eventData.MessageId, DateTime.UtcNow))
        {
            _logger.LogDebug(
                "Skip duplicated chat realtime forward event. messageId={MessageId}",
                eventData.MessageId);
            return;
        }

        CleanupProcessedMessages();

        var receiverIds = eventData.ReceiverIds.Distinct().ToHashSet();
        if (receiverIds.Count == 0)
        {
            _logger.LogInformation(
                "Chat realtime forward skipped because no receivers were resolved. messageId={MessageId}, conversationId={ConversationId}",
                eventData.MessageId,
                eventData.ConversationId);
            return;
        }

        var onlineConnections = await _webSocketConnectionService.GetOnlineUsersAsync();
        var onlineReceiverIds = onlineConnections
            .Where(user => user.UserId.HasValue
                           && receiverIds.Contains(user.UserId.Value))
            .Select(user => user.UserId!.Value)
            .Distinct()
            .ToList();

        _logger.LogInformation(
            "Chat realtime forward handling. messageId={MessageId}, conversationId={ConversationId}, receivers={ReceiverCount}, onlineUsers={OnlineUserCount}, onlineReceivers={OnlineReceiverCount}",
            eventData.MessageId,
            eventData.ConversationId,
            receiverIds.Count,
            onlineConnections.Count,
            onlineReceiverIds.Count);

        if (onlineReceiverIds.Count == 0)
        {
            _logger.LogWarning(
                "Chat realtime forward found no online receiver users. messageId={MessageId}, receiverIds={ReceiverIds}",
                eventData.MessageId,
                string.Join(",", receiverIds));
            return;
        }

        var payload = new
        {
            messageId = eventData.MessageId,
            conversationId = eventData.ConversationId,
            senderId = eventData.SenderId,
            content = eventData.Content,
            lastMessage = eventData.Content,
            creationTime = eventData.CreationTime
        };

        await _webSocketConnectionService.SendToUsersAsync(onlineReceiverIds, "ChatMessage", payload);

        _logger.LogInformation(
            "Chat realtime forward sent websocket event. messageId={MessageId}, deliveredUsers={DeliveredCount}",
            eventData.MessageId,
            onlineReceiverIds.Count);
    }

    private void CleanupProcessedMessages()
    {
        var now = DateTime.UtcNow;
        foreach (var kvp in _processedMessages)
        {
            if (now - kvp.Value > TimeSpan.FromSeconds(DedupTtlSeconds))
            {
                _processedMessages.TryRemove(kvp.Key, out _);
            }
        }
    }
}
